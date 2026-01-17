using System.IO;
using System.IO.Compression;
using VsixExplorer.Models;
using Xunit;

namespace VsixExplorer.Tests;

public class VsixPackageTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly List<string> _tempFiles = [];

    public VsixPackageTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"VsixExplorerTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDirectory);
    }

    public void Dispose()
    {
        foreach (var file in _tempFiles)
        {
            try { File.Delete(file); } catch { }
        }
        try { Directory.Delete(_tempDirectory, recursive: true); } catch { }
        GC.SuppressFinalize(this);
    }

    private string CreateTestVsix(Dictionary<string, string>? entries = null)
    {
        entries ??= new Dictionary<string, string>
        {
            { "[Content_Types].xml", "<?xml version=\"1.0\" encoding=\"utf-8\"?><Types></Types>" },
            { "extension.vsixmanifest", "<PackageManifest></PackageManifest>" },
            { "readme.md", "# Test Extension" }
        };

        var vsixPath = Path.Combine(_tempDirectory, $"test_{Guid.NewGuid():N}.vsix");
        using (var archive = ZipFile.Open(vsixPath, ZipArchiveMode.Create))
        {
            foreach (var entry in entries)
            {
                var zipEntry = archive.CreateEntry(entry.Key);
                using var writer = new StreamWriter(zipEntry.Open());
                writer.Write(entry.Value);
            }
        }
        _tempFiles.Add(vsixPath);
        return vsixPath;
    }

    private string CreateTempFile(string content, string extension = ".txt")
    {
        var path = Path.Combine(_tempDirectory, $"temp_{Guid.NewGuid():N}{extension}");
        File.WriteAllText(path, content);
        _tempFiles.Add(path);
        return path;
    }

    [Fact]
    public void Open_LoadsEntriesFromVsix()
    {
        var vsixPath = CreateTestVsix();
        using var package = new VsixPackage();

        package.Open(vsixPath);

        Assert.True(package.IsOpen);
        Assert.Equal(vsixPath, package.FilePath);
        Assert.Equal(3, package.Entries.Count);
        Assert.False(package.IsModified);
    }

    [Fact]
    public void Open_LoadsTextContentForTextFiles()
    {
        var vsixPath = CreateTestVsix();
        using var package = new VsixPackage();

        package.Open(vsixPath);

        var readme = package.Entries.FirstOrDefault(e => e.Path == "readme.md");
        Assert.NotNull(readme);
        Assert.Equal("# Test Extension", readme.TextContent);
    }

    [Fact]
    public void Open_ThrowsForInvalidPath()
    {
        using var package = new VsixPackage();

        Assert.Throws<FileNotFoundException>(() => package.Open("nonexistent.vsix"));
    }

    [Fact]
    public void Close_ClearsPackageState()
    {
        var vsixPath = CreateTestVsix();
        using var package = new VsixPackage();
        package.Open(vsixPath);

        package.Close();

        Assert.False(package.IsOpen);
        Assert.Null(package.FilePath);
        Assert.Empty(package.Entries);
    }

    [Fact]
    public void Save_PersistsTextChanges()
    {
        var vsixPath = CreateTestVsix();
        using var package = new VsixPackage();
        package.Open(vsixPath);

        var readme = package.Entries.First(e => e.Path == "readme.md");
        readme.TextContent = "# Updated Content";
        package.MarkModified();
        package.Save();

        // Reopen and verify
        package.Close();
        package.Open(vsixPath);
        var updatedReadme = package.Entries.First(e => e.Path == "readme.md");
        Assert.Equal("# Updated Content", updatedReadme.TextContent);
    }

    [Fact]
    public void SaveAs_CreatesNewFile()
    {
        var vsixPath = CreateTestVsix();
        var newPath = Path.Combine(_tempDirectory, "saved.vsix");
        _tempFiles.Add(newPath);

        using var package = new VsixPackage();
        package.Open(vsixPath);

        var readme = package.Entries.First(e => e.Path == "readme.md");
        readme.TextContent = "# New Content";
        package.MarkModified();
        package.Save(newPath);

        Assert.True(File.Exists(newPath));
        Assert.Equal(newPath, package.FilePath);

        // Verify new file has changes
        using var verifyPackage = new VsixPackage();
        verifyPackage.Open(newPath);
        var savedReadme = verifyPackage.Entries.First(e => e.Path == "readme.md");
        Assert.Equal("# New Content", savedReadme.TextContent);
    }

    [Fact]
    public void AddFile_AddsEntryToPackage()
    {
        var vsixPath = CreateTestVsix();
        var newFilePath = CreateTempFile("New file content", ".txt");

        using var package = new VsixPackage();
        package.Open(vsixPath);
        var initialCount = package.Entries.Count;

        var entry = package.AddFile(newFilePath, "newfile.txt");

        Assert.Equal(initialCount + 1, package.Entries.Count);
        Assert.True(package.IsModified);
        Assert.Contains(package.Entries, e => e.Path == "newfile.txt");
    }

    [Fact]
    public void AddFile_SupportsNestedPaths()
    {
        var vsixPath = CreateTestVsix();
        var newFilePath = CreateTempFile("Nested content", ".json");

        using var package = new VsixPackage();
        package.Open(vsixPath);

        package.AddFile(newFilePath, "folder/subfolder/config.json");

        Assert.Contains(package.Entries, e => e.Path == "folder/subfolder/config.json");
    }

    [Fact]
    public void AddFile_ReplacesExistingEntry()
    {
        var vsixPath = CreateTestVsix();
        var newFilePath = CreateTempFile("Replaced content", ".md");

        using var package = new VsixPackage();
        package.Open(vsixPath);
        var initialCount = package.Entries.Count;

        package.AddFile(newFilePath, "readme.md");

        Assert.Equal(initialCount, package.Entries.Count); // Count should remain same
    }

    [Fact]
    public void AddFile_ThrowsWhenNotOpen()
    {
        using var package = new VsixPackage();
        var tempFile = CreateTempFile("content");

        Assert.Throws<InvalidOperationException>(() => package.AddFile(tempFile, "file.txt"));
    }

    [Fact]
    public void ExtractFile_ExtractsToDestination()
    {
        var vsixPath = CreateTestVsix();
        var destPath = Path.Combine(_tempDirectory, "extracted.md");
        _tempFiles.Add(destPath);

        using var package = new VsixPackage();
        package.Open(vsixPath);

        package.ExtractFile("readme.md", destPath);

        Assert.True(File.Exists(destPath));
        Assert.Equal("# Test Extension", File.ReadAllText(destPath));
    }

    [Fact]
    public void ExtractFile_CreatesDirectoryIfNeeded()
    {
        var vsixPath = CreateTestVsix();
        var destPath = Path.Combine(_tempDirectory, "subdir", "nested", "extracted.md");

        using var package = new VsixPackage();
        package.Open(vsixPath);

        package.ExtractFile("readme.md", destPath);

        Assert.True(File.Exists(destPath));
    }

    [Fact]
    public void ExtractFile_ThrowsForNonexistentEntry()
    {
        var vsixPath = CreateTestVsix();
        using var package = new VsixPackage();
        package.Open(vsixPath);

        Assert.Throws<FileNotFoundException>(() => 
            package.ExtractFile("nonexistent.txt", Path.Combine(_tempDirectory, "out.txt")));
    }

    [Fact]
    public void RemoveFile_RemovesEntryFromPackage()
    {
        var vsixPath = CreateTestVsix();
        using var package = new VsixPackage();
        package.Open(vsixPath);
        var initialCount = package.Entries.Count;

        package.RemoveFile("readme.md");

        Assert.Equal(initialCount - 1, package.Entries.Count);
        Assert.True(package.IsModified);
        Assert.DoesNotContain(package.Entries, e => e.Path == "readme.md");
    }

    [Fact]
    public void RemoveFile_PersistsAfterSave()
    {
        var vsixPath = CreateTestVsix();
        using var package = new VsixPackage();
        package.Open(vsixPath);

        package.RemoveFile("readme.md");
        package.Save();

        // Reopen and verify
        package.Close();
        package.Open(vsixPath);
        Assert.DoesNotContain(package.Entries, e => e.Path == "readme.md");
    }

    [Fact]
    public void GetEntryBytes_ReturnsBinaryContent()
    {
        var entries = new Dictionary<string, string>
        {
            { "test.txt", "Hello World" }
        };
        var vsixPath = CreateTestVsix(entries);

        using var package = new VsixPackage();
        package.Open(vsixPath);

        var bytes = package.GetEntryBytes("test.txt");

        Assert.Equal("Hello World", System.Text.Encoding.UTF8.GetString(bytes));
    }

    [Fact]
    public void MarkModified_SetsIsModifiedFlag()
    {
        var vsixPath = CreateTestVsix();
        using var package = new VsixPackage();
        package.Open(vsixPath);
        Assert.False(package.IsModified);

        package.MarkModified();

        Assert.True(package.IsModified);
    }

    [Fact]
    public void Save_ClearsIsModifiedFlag()
    {
        var vsixPath = CreateTestVsix();
        using var package = new VsixPackage();
        package.Open(vsixPath);
        package.MarkModified();

        package.Save();

        Assert.False(package.IsModified);
    }

    [Fact]
    public void Dispose_ClosesPackage()
    {
        var vsixPath = CreateTestVsix();
        var package = new VsixPackage();
        package.Open(vsixPath);

        package.Dispose();

        Assert.False(package.IsOpen);
    }

    [Fact]
    public void Open_ClosesExistingPackageFirst()
    {
        var vsix1 = CreateTestVsix(new Dictionary<string, string> { { "file1.txt", "content1" } });
        var vsix2 = CreateTestVsix(new Dictionary<string, string> { { "file2.txt", "content2" } });

        using var package = new VsixPackage();
        package.Open(vsix1);
        Assert.Contains(package.Entries, e => e.Path == "file1.txt");

        package.Open(vsix2);

        Assert.DoesNotContain(package.Entries, e => e.Path == "file1.txt");
        Assert.Contains(package.Entries, e => e.Path == "file2.txt");
    }
}
