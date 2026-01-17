using VsixExplorer.Models;
using VsixExplorer.ViewModels;
using Xunit;

namespace VsixExplorer.Tests;

public class TreeNodeViewModelTests
{
    [Fact]
    public void Constructor_SetsPropertiesCorrectly()
    {
        var entry = new VsixEntry("file.txt", 100);
        var node = new TreeNodeViewModel("file.txt", isFolder: false, entry: entry);

        Assert.Equal("file.txt", node.Name);
        Assert.False(node.IsFolder);
        Assert.Same(entry, node.Entry);
        Assert.Empty(node.Children);
    }

    [Fact]
    public void Constructor_FolderHasNoEntry()
    {
        var node = new TreeNodeViewModel("folder", isFolder: true);

        Assert.Equal("folder", node.Name);
        Assert.True(node.IsFolder);
        Assert.Null(node.Entry);
    }

    [Fact]
    public void BuildTree_CreatesHierarchy()
    {
        var entries = new[]
        {
            new VsixEntry("root.txt", 100),
            new VsixEntry("folder/nested.txt", 200),
            new VsixEntry("folder/deep/file.txt", 300)
        };

        var tree = TreeNodeViewModel.BuildTree(entries);

        Assert.Equal(2, tree.Count); // root.txt and folder
        
        var folder = tree.First(n => n.Name == "folder");
        Assert.True(folder.IsFolder);
        Assert.Equal(2, folder.Children.Count); // nested.txt and deep
        
        var deep = folder.Children.First(n => n.Name == "deep");
        Assert.True(deep.IsFolder);
        Assert.Single(deep.Children);
    }

    [Fact]
    public void BuildTree_SortsFoldersBeforeFiles()
    {
        var entries = new[]
        {
            new VsixEntry("zebra.txt", 100),
            new VsixEntry("apple.txt", 100),
            new VsixEntry("beta/file.txt", 100),
            new VsixEntry("alpha/file.txt", 100)
        };

        var tree = TreeNodeViewModel.BuildTree(entries);

        // Folders should come first, then files
        Assert.True(tree[0].IsFolder); // alpha folder
        Assert.True(tree[1].IsFolder); // beta folder
        Assert.False(tree[2].IsFolder); // apple.txt
        Assert.False(tree[3].IsFolder); // zebra.txt
    }

    [Fact]
    public void BuildTree_SortsAlphabetically()
    {
        var entries = new[]
        {
            new VsixEntry("charlie.txt", 100),
            new VsixEntry("alpha.txt", 100),
            new VsixEntry("bravo.txt", 100)
        };

        var tree = TreeNodeViewModel.BuildTree(entries);

        Assert.Equal("alpha.txt", tree[0].Name);
        Assert.Equal("bravo.txt", tree[1].Name);
        Assert.Equal("charlie.txt", tree[2].Name);
    }

    [Fact]
    public void BuildTree_SetsParentReferences()
    {
        var entries = new[]
        {
            new VsixEntry("folder/nested/file.txt", 100)
        };

        var tree = TreeNodeViewModel.BuildTree(entries);

        var folder = tree.First();
        var nested = folder.Children.First();
        var file = nested.Children.First();

        // Root nodes have a parent (the invisible root), verify child relationships
        Assert.NotNull(folder.Parent); // Root folder has invisible root as parent
        Assert.Same(folder, nested.Parent);
        Assert.Same(nested, file.Parent);
    }

    [Fact]
    public void FullPath_ReturnsCorrectPath()
    {
        var entries = new[]
        {
            new VsixEntry("folder/nested/file.txt", 100)
        };

        var tree = TreeNodeViewModel.BuildTree(entries);
        var folder = tree.First();
        var nested = folder.Children.First();
        var file = nested.Children.First();

        Assert.Equal("folder", folder.FullPath);
        Assert.Equal("folder/nested", nested.FullPath);
        Assert.Equal("folder/nested/file.txt", file.FullPath);
    }

    [Fact]
    public void IsExpanded_DefaultsFalse()
    {
        var node = new TreeNodeViewModel("test", isFolder: true);
        Assert.False(node.IsExpanded);
    }

    [Fact]
    public void IsExpanded_RaisesPropertyChanged()
    {
        var node = new TreeNodeViewModel("test", isFolder: true);
        var raised = false;
        node.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(TreeNodeViewModel.IsExpanded))
                raised = true;
        };

        node.IsExpanded = true;

        Assert.True(raised);
    }

    [Fact]
    public void IsSelected_DefaultsFalse()
    {
        var node = new TreeNodeViewModel("test", isFolder: false);
        Assert.False(node.IsSelected);
    }

    [Fact]
    public void IsSelected_RaisesPropertyChanged()
    {
        var node = new TreeNodeViewModel("test", isFolder: false);
        var raised = false;
        node.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(TreeNodeViewModel.IsSelected))
                raised = true;
        };

        node.IsSelected = true;

        Assert.True(raised);
    }

    [Fact]
    public void ExpandToRoot_ExpandsAllParents()
    {
        var entries = new[]
        {
            new VsixEntry("a/b/c/file.txt", 100)
        };

        var tree = TreeNodeViewModel.BuildTree(entries);
        var a = tree.First();
        var b = a.Children.First();
        var c = b.Children.First();
        var file = c.Children.First();

        Assert.False(a.IsExpanded);
        Assert.False(b.IsExpanded);
        Assert.False(c.IsExpanded);

        file.ExpandToRoot();

        Assert.True(a.IsExpanded);
        Assert.True(b.IsExpanded);
        Assert.True(c.IsExpanded);
    }

    [Fact]
    public void CanEdit_ReturnsTrueForEditableEntry()
    {
        var entry = new VsixEntry("file.txt", 100);
        var node = new TreeNodeViewModel("file.txt", isFolder: false, entry: entry);

        Assert.True(node.CanEdit);
    }

    [Fact]
    public void CanEdit_ReturnsFalseForFolder()
    {
        var node = new TreeNodeViewModel("folder", isFolder: true);

        Assert.False(node.CanEdit);
    }

    [Fact]
    public void CanEdit_ReturnsFalseForReadOnlyEntry()
    {
        var entry = new VsixEntry("[Content_Types].xml", 100);
        var node = new TreeNodeViewModel("[Content_Types].xml", isFolder: false, entry: entry);

        Assert.False(node.CanEdit);
    }

    [Fact]
    public void IsReadOnly_ReflectsEntryState()
    {
        var readOnlyEntry = new VsixEntry("[Content_Types].xml", 100);
        var normalEntry = new VsixEntry("readme.md", 100);

        var readOnlyNode = new TreeNodeViewModel("[Content_Types].xml", false, readOnlyEntry);
        var normalNode = new TreeNodeViewModel("readme.md", false, normalEntry);

        Assert.True(readOnlyNode.IsReadOnly);
        Assert.False(normalNode.IsReadOnly);
    }

    [Fact]
    public void BuildTree_HandlesEmptyEntries()
    {
        var entries = Array.Empty<VsixEntry>();

        var tree = TreeNodeViewModel.BuildTree(entries);

        Assert.Empty(tree);
    }

    [Fact]
    public void BuildTree_HandlesDuplicateFolderPaths()
    {
        var entries = new[]
        {
            new VsixEntry("folder/file1.txt", 100),
            new VsixEntry("folder/file2.txt", 200)
        };

        var tree = TreeNodeViewModel.BuildTree(entries);

        Assert.Single(tree); // Only one folder node
        var folder = tree.First();
        Assert.Equal(2, folder.Children.Count); // Two files
    }

    [Fact]
    public void BuildTree_NormalizesPathSeparators()
    {
        var entries = new[]
        {
            new VsixEntry("folder\\subfolder\\file.txt", 100)
        };

        var tree = TreeNodeViewModel.BuildTree(entries);

        Assert.Single(tree);
        Assert.Equal("folder", tree.First().Name);
    }
}
