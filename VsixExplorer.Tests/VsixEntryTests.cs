using VsixExplorer.Models;
using Xunit;

namespace VsixExplorer.Tests;

public class VsixEntryTests
{
    [Theory]
    [InlineData("file.txt", true)]
    [InlineData("file.xml", true)]
    [InlineData("file.json", true)]
    [InlineData("file.cs", true)]
    [InlineData("file.vsixmanifest", true)]
    [InlineData("file.md", true)]
    [InlineData("file.yml", true)]
    [InlineData("file.html", true)]
    [InlineData("file.css", true)]
    [InlineData("file.js", true)]
    [InlineData("file.ts", true)]
    [InlineData("file.pkgdef", true)]
    [InlineData("file.vsct", true)]
    public void IsTextFile_ReturnsTrue_ForTextExtensions(string path, bool expected)
    {
        var entry = new VsixEntry(path, 100);
        Assert.Equal(expected, entry.IsTextFile);
    }

    [Theory]
    [InlineData("LICENSE")]
    [InlineData("license")]
    [InlineData("LiCeNsE")]
    public void IsTextFile_ReturnsTrue_ForExtensionlessLicense(string path)
    {
        var entry = new VsixEntry(path, 100);
        Assert.True(entry.IsTextFile);
    }

    [Theory]
    [InlineData("file.dll", false)]
    [InlineData("file.exe", false)]
    [InlineData("file.png", false)]
    [InlineData("file.jpg", false)]
    [InlineData("file.zip", false)]
    [InlineData("file.pdf", false)]
    [InlineData("LICENSES", false)]
    [InlineData("file", false)] // No extension
    public void IsTextFile_ReturnsFalse_ForBinaryExtensions(string path, bool expected)
    {
        var entry = new VsixEntry(path, 100);
        Assert.Equal(expected, entry.IsTextFile);
    }

    [Theory]
    [InlineData("image.bmp", true)]
    [InlineData("image.gif", true)]
    [InlineData("image.ico", true)]
    [InlineData("image.jpg", true)]
    [InlineData("image.jpeg", true)]
    [InlineData("image.png", true)]
    [InlineData("image.tif", true)]
    [InlineData("image.tiff", true)]
    [InlineData("IMAGE.PNG", true)]
    [InlineData("file.pdf", false)]
    [InlineData("folder/", false)]
    public void IsImageFile_DetectsSupportedImageExtensions(string path, bool expected)
    {
        var entry = new VsixEntry(path, 100);

        Assert.Equal(expected, entry.IsImageFile);
    }

    [Theory]
    [InlineData("[Content_Types].xml", true)]
    [InlineData("_rels/.rels", true)]
    [InlineData("folder/_rels/something.rels", true)]
    public void IsReadOnly_ReturnsTrue_ForOpcFiles(string path, bool expected)
    {
        var entry = new VsixEntry(path, 100);
        Assert.Equal(expected, entry.IsReadOnly);
    }

    [Theory]
    [InlineData("extension.vsixmanifest", false)]
    [InlineData("content/file.xml", false)]
    [InlineData("some/path/data.json", false)]
    public void IsReadOnly_ReturnsFalse_ForNormalFiles(string path, bool expected)
    {
        var entry = new VsixEntry(path, 100);
        Assert.Equal(expected, entry.IsReadOnly);
    }

    [Fact]
    public void CanEdit_ReturnsTrueForEditableTextFiles()
    {
        var entry = new VsixEntry("readme.md", 100);
        Assert.True(entry.CanEdit);
    }

    [Fact]
    public void CanEdit_ReturnsFalse_ForReadOnlyFiles()
    {
        var entry = new VsixEntry("[Content_Types].xml", 100);
        Assert.False(entry.CanEdit);
    }

    [Fact]
    public void CanEdit_ReturnsFalse_ForBinaryFiles()
    {
        var entry = new VsixEntry("image.png", 100);
        Assert.False(entry.CanEdit);
    }

    [Fact]
    public void TextContent_SetMarksEntryAsModified()
    {
        var entry = new VsixEntry("file.txt", 100);
        Assert.False(entry.IsModified);

        entry.TextContent = "Hello World";

        Assert.True(entry.IsModified);
        Assert.Equal("Hello World", entry.TextContent);
    }

    [Fact]
    public void TextContent_ThrowsForReadOnlyFiles()
    {
        var entry = new VsixEntry("[Content_Types].xml", 100);
        
        Assert.Throws<InvalidOperationException>(() => entry.TextContent = "test");
    }

    [Fact]
    public void MarkSaved_ClearsModifiedFlag()
    {
        var entry = new VsixEntry("file.txt", 100);
        entry.TextContent = "modified";
        Assert.True(entry.IsModified);

        entry.MarkSaved();

        Assert.False(entry.IsModified);
    }

    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(512, "512 B")]
    [InlineData(1024, "1 KB")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(1048576, "1 MB")]
    [InlineData(1572864, "1.5 MB")]
    public void SizeDisplay_FormatsCorrectly(long bytes, string expected)
    {
        var entry = new VsixEntry("file.txt", bytes);
        Assert.Equal(expected, entry.SizeDisplay);
    }

    [Theory]
    [InlineData("path/to/file.txt", "file.txt")]
    [InlineData("file.txt", "file.txt")]
    [InlineData("deeply/nested/path/document.xml", "document.xml")]
    public void Name_ExtractsFileNameFromPath(string path, string expectedName)
    {
        var entry = new VsixEntry(path, 100);
        Assert.Equal(expectedName, entry.Name);
    }

    [Theory]
    [InlineData("file.txt", ".txt")]
    [InlineData("file.vsixmanifest", ".vsixmanifest")]
    [InlineData("noextension", "")]
    public void Extension_ExtractsCorrectly(string path, string expectedExtension)
    {
        var entry = new VsixEntry(path, 100);
        Assert.Equal(expectedExtension, entry.Extension);
    }

    [Theory]
    [InlineData("folder/", true)]
    [InlineData("path/to/folder/", true)]
    [InlineData("file.txt", false)]
    public void IsDirectory_DetectsDirectoryEntries(string path, bool expected)
    {
        var entry = new VsixEntry(path, 0);
        Assert.Equal(expected, entry.IsDirectory);
    }

    [Fact]
    public void PropertyChanged_RaisedWhenTextContentChanges()
    {
        var entry = new VsixEntry("file.txt", 100);
        var propertyNames = new List<string>();
        entry.PropertyChanged += (s, e) => propertyNames.Add(e.PropertyName!);

        entry.TextContent = "new content";

        Assert.Contains("TextContent", propertyNames);
        Assert.Contains("IsModified", propertyNames);
    }
}
