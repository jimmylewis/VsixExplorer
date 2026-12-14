using System.IO;
using System.IO.Compression;
using VsixExplorer.Models;
using VsixExplorer.ViewModels;
using Xunit;

namespace VsixExplorer.Tests;

public class MainViewModelTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly List<string> _tempFiles = [];

    public MainViewModelTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"VsixExplorerVMTests_{Guid.NewGuid():N}");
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
            { "[Content_Types].xml", "<?xml version=\"1.0\"?><Types></Types>" },
            { "extension.vsixmanifest", "<PackageManifest></PackageManifest>" },
            { "readme.md", "# Test Extension" },
            { "content/file.txt", "Some content" }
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

    private string CreateTestVsixWithImage()
    {
        var vsixPath = CreateTestVsix();
        using var archive = ZipFile.Open(vsixPath, ZipArchiveMode.Update);
        var imageEntry = archive.CreateEntry("images/test.png");
        using var stream = imageEntry.Open();
        var imageBytes = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4z8DwHwAFAAH/iZk9HQAAAABJRU5ErkJggg==");
        stream.Write(imageBytes);
        return vsixPath;
    }

    [Fact]
    public void Constructor_InitializesProperties()
    {
        using var vm = new MainViewModel();

        Assert.NotNull(vm.TreeNodes);
        Assert.Empty(vm.TreeNodes);
        Assert.Null(vm.SelectedNode);
        Assert.Equal(string.Empty, vm.EditorContent);
        Assert.True(vm.IsEditorReadOnly);
        Assert.Equal("Ready", vm.StatusMessage);
        Assert.False(vm.IsPackageOpen);
    }

    [Fact]
    public void Constructor_InitializesCommands()
    {
        using var vm = new MainViewModel();

        Assert.NotNull(vm.OpenCommand);
        Assert.NotNull(vm.SaveCommand);
        Assert.NotNull(vm.SaveAsCommand);
        Assert.NotNull(vm.CloseCommand);
        Assert.NotNull(vm.ExtractSelectedCommand);
        Assert.NotNull(vm.DeleteSelectedCommand);
    }

    [Fact]
    public void OpenStartupPackage_NoArguments_LeavesPackageClosed()
    {
        using var vm = new MainViewModel();

        App.OpenStartupPackage(vm, []);

        Assert.False(vm.IsPackageOpen);
        Assert.Empty(vm.TreeNodes);
    }

    [Fact]
    public void OpenStartupPackage_OpensFirstArgumentWithSpaces()
    {
        using var vm = new MainViewModel();
        var vsixPath = Path.Combine(_tempDirectory, "test package.vsix");
        File.Move(CreateTestVsix(), vsixPath);
        _tempFiles.Add(vsixPath);

        App.OpenStartupPackage(vm, [vsixPath, "ignored.vsix"]);

        Assert.True(vm.IsPackageOpen);
        Assert.NotEmpty(vm.TreeNodes);
        Assert.Contains(Path.GetFileName(vsixPath), vm.WindowTitle);
    }

    [Fact]
    public void OpenPackage_LoadsTreeNodes()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();

        vm.OpenPackage(vsixPath);

        Assert.True(vm.IsPackageOpen);
        Assert.NotEmpty(vm.TreeNodes);
    }

    [Fact]
    public void OpenPackage_UpdatesWindowTitle()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();

        vm.OpenPackage(vsixPath);

        Assert.Contains(Path.GetFileName(vsixPath), vm.WindowTitle);
        Assert.Contains("VSIX Explorer", vm.WindowTitle);
    }

    [Fact]
    public void OpenPackage_UpdatesStatusMessage()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();

        vm.OpenPackage(vsixPath);

        Assert.Contains("Opened", vm.StatusMessage);
    }

    [Fact]
    public void WindowTitle_ShowsAsteriskWhenModified()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        // Find and select an editable file
        var editableNode = FindEditableNode(vm.TreeNodes);
        Assert.NotNull(editableNode);
        vm.SelectedNode = editableNode;

        // Modify content
        vm.EditorContent = "Modified content";

        Assert.Contains("*", vm.WindowTitle);
    }

    [Fact]
    public void SelectedNode_LoadsTextContent()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        var readmeNode = FindNodeByName(vm.TreeNodes, "readme.md");
        Assert.NotNull(readmeNode);

        vm.SelectedNode = readmeNode;

        Assert.Equal("# Test Extension", vm.EditorContent);
        Assert.False(vm.IsEditorReadOnly);
    }

    [Fact]
    public void SelectedNode_LoadsImagePreview_AndClearsItForTextFiles()
    {
        using var vm = new MainViewModel();
        vm.OpenPackage(CreateTestVsixWithImage());

        var imageNode = FindNodeByName(vm.TreeNodes, "test.png");
        Assert.NotNull(imageNode);

        vm.SelectedNode = imageNode;

        Assert.True(vm.IsImagePreviewVisible);
        Assert.NotNull(vm.ImagePreviewSource);
        Assert.True(vm.IsEditorReadOnly);

        vm.SelectedNode = FindNodeByName(vm.TreeNodes, "readme.md");

        Assert.False(vm.IsImagePreviewVisible);
        Assert.Null(vm.ImagePreviewSource);
        Assert.Equal("# Test Extension", vm.EditorContent);
    }

    [Fact]
    public void SelectedNode_ReadOnlyForOpcFiles()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        var contentTypesNode = FindNodeByName(vm.TreeNodes, "[Content_Types].xml");
        Assert.NotNull(contentTypesNode);

        vm.SelectedNode = contentTypesNode;

        Assert.True(vm.IsEditorReadOnly);
    }

    [Fact]
    public void EditorContent_UpdatesEntryWhenChanged()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        var readmeNode = FindNodeByName(vm.TreeNodes, "readme.md");
        vm.SelectedNode = readmeNode;

        vm.EditorContent = "# Updated";

        Assert.Equal("# Updated", readmeNode!.Entry!.TextContent);
    }

    [Fact]
    public void AddFiles_AddsToPackage()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);
        var initialCount = CountAllNodes(vm.TreeNodes);

        var tempFile = Path.Combine(_tempDirectory, "newfile.txt");
        File.WriteAllText(tempFile, "New content");
        _tempFiles.Add(tempFile);

        vm.AddFiles([tempFile]);

        var newCount = CountAllNodes(vm.TreeNodes);
        Assert.True(newCount > initialCount);
    }

    [Fact]
    public void AddFiles_ToFolder()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        var tempFile = Path.Combine(_tempDirectory, "nested.txt");
        File.WriteAllText(tempFile, "Nested content");
        _tempFiles.Add(tempFile);

        vm.AddFiles([tempFile], "content");

        var contentFolder = FindNodeByName(vm.TreeNodes, "content");
        Assert.NotNull(contentFolder);
        Assert.Contains(contentFolder.Children, n => n.Name == "nested.txt");
    }

    [Fact]
    public void SaveCommand_CanExecute_FalseWhenNotModified()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        Assert.False(vm.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void SaveCommand_CanExecute_TrueWhenModified()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        var editableNode = FindEditableNode(vm.TreeNodes);
        vm.SelectedNode = editableNode;
        vm.EditorContent = "Changed";

        Assert.True(vm.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void CloseCommand_CanExecute_TrueWhenOpen()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        Assert.True(vm.CloseCommand.CanExecute(null));
    }

    [Fact]
    public void CloseCommand_CanExecute_FalseWhenClosed()
    {
        using var vm = new MainViewModel();

        Assert.False(vm.CloseCommand.CanExecute(null));
    }

    [Fact]
    public void ExtractSelectedCommand_CanExecute_TrueWhenFileSelected()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        var fileNode = FindNodeByName(vm.TreeNodes, "readme.md");
        vm.SelectedNode = fileNode;

        Assert.True(vm.ExtractSelectedCommand.CanExecute(null));
    }

    [Fact]
    public void ExtractSelectedCommand_CanExecute_FalseWhenFolderSelected()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        var folderNode = FindNodeByName(vm.TreeNodes, "content");
        vm.SelectedNode = folderNode;

        Assert.False(vm.ExtractSelectedCommand.CanExecute(null));
    }

    [Fact]
    public void DeleteSelectedCommand_CanExecute_FalseForReadOnlyFiles()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        var contentTypesNode = FindNodeByName(vm.TreeNodes, "[Content_Types].xml");
        vm.SelectedNode = contentTypesNode;

        Assert.False(vm.DeleteSelectedCommand.CanExecute(null));
    }

    [Fact]
    public void DeleteSelectedCommand_CanExecute_TrueForNormalFiles()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        var readmeNode = FindNodeByName(vm.TreeNodes, "readme.md");
        vm.SelectedNode = readmeNode;

        Assert.True(vm.DeleteSelectedCommand.CanExecute(null));
    }

    [Fact]
    public void ExtractToFolder_ExtractsFile()
    {
        using var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        var readmeNode = FindNodeByName(vm.TreeNodes, "readme.md");
        Assert.NotNull(readmeNode?.Entry);

        vm.ExtractToFolder(readmeNode.Entry, _tempDirectory);

        var extractedPath = Path.Combine(_tempDirectory, "readme.md");
        Assert.True(File.Exists(extractedPath));
        _tempFiles.Add(extractedPath);
    }

    [Fact]
    public void PropertyChanged_RaisedForStatusMessage()
    {
        using var vm = new MainViewModel();
        var raised = false;
        vm.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.StatusMessage))
                raised = true;
        };

        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        Assert.True(raised);
    }

    [Fact]
    public void PropertyChanged_RaisedForIsPackageOpen()
    {
        using var vm = new MainViewModel();
        var raised = false;
        vm.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.IsPackageOpen))
                raised = true;
        };

        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        Assert.True(raised);
    }

    [Fact]
    public void Dispose_CleansUpResources()
    {
        var vm = new MainViewModel();
        var vsixPath = CreateTestVsix();
        vm.OpenPackage(vsixPath);

        vm.Dispose();

        Assert.False(vm.IsPackageOpen);
    }

    private static TreeNodeViewModel? FindNodeByName(IEnumerable<TreeNodeViewModel> nodes, string name)
    {
        foreach (var node in nodes)
        {
            if (node.Name == name)
                return node;
            
            var found = FindNodeByName(node.Children, name);
            if (found != null)
                return found;
        }
        return null;
    }

    private static TreeNodeViewModel? FindEditableNode(IEnumerable<TreeNodeViewModel> nodes)
    {
        foreach (var node in nodes)
        {
            if (node.CanEdit)
                return node;
            
            var found = FindEditableNode(node.Children);
            if (found != null)
                return found;
        }
        return null;
    }

    private static int CountAllNodes(IEnumerable<TreeNodeViewModel> nodes)
    {
        int count = 0;
        foreach (var node in nodes)
        {
            count++;
            count += CountAllNodes(node.Children);
        }
        return count;
    }
}
