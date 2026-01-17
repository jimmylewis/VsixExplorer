using VsixExplorer.Converters;
using VsixExplorer.Models;
using VsixExplorer.ViewModels;
using Xunit;

namespace VsixExplorer.Tests;

public class ConverterTests
{
    [Fact]
    public void BoolToVisibilityConverter_TrueReturnsVisible()
    {
        var converter = new BoolToVisibilityConverter();
        
        var result = converter.Convert(true, typeof(System.Windows.Visibility), null!, null!);
        
        Assert.Equal(System.Windows.Visibility.Visible, result);
    }

    [Fact]
    public void BoolToVisibilityConverter_FalseReturnsCollapsed()
    {
        var converter = new BoolToVisibilityConverter();
        
        var result = converter.Convert(false, typeof(System.Windows.Visibility), null!, null!);
        
        Assert.Equal(System.Windows.Visibility.Collapsed, result);
    }

    [Fact]
    public void BoolToVisibilityConverter_ConvertBack_VisibleReturnsTrue()
    {
        var converter = new BoolToVisibilityConverter();
        
        var result = converter.ConvertBack(System.Windows.Visibility.Visible, typeof(bool), null!, null!);
        
        Assert.Equal(true, result);
    }

    [Fact]
    public void BoolToVisibilityConverter_ConvertBack_CollapsedReturnsFalse()
    {
        var converter = new BoolToVisibilityConverter();
        
        var result = converter.ConvertBack(System.Windows.Visibility.Collapsed, typeof(bool), null!, null!);
        
        Assert.Equal(false, result);
    }

    [Fact]
    public void InverseBoolToVisibilityConverter_TrueReturnsCollapsed()
    {
        var converter = new InverseBoolToVisibilityConverter();
        
        var result = converter.Convert(true, typeof(System.Windows.Visibility), null!, null!);
        
        Assert.Equal(System.Windows.Visibility.Collapsed, result);
    }

    [Fact]
    public void InverseBoolToVisibilityConverter_FalseReturnsVisible()
    {
        var converter = new InverseBoolToVisibilityConverter();
        
        var result = converter.Convert(false, typeof(System.Windows.Visibility), null!, null!);
        
        Assert.Equal(System.Windows.Visibility.Visible, result);
    }

    [Fact]
    public void TreeNodeIconConverter_FolderCollapsed_ReturnsFolderIcon()
    {
        var converter = new TreeNodeIconConverter();
        var node = new TreeNodeViewModel("folder", isFolder: true) { IsExpanded = false };
        
        var result = converter.Convert(node, typeof(string), null!, null!);
        
        Assert.Equal("📁", result);
    }

    [Fact]
    public void TreeNodeIconConverter_FolderExpanded_ReturnsOpenFolderIcon()
    {
        var converter = new TreeNodeIconConverter();
        var node = new TreeNodeViewModel("folder", isFolder: true) { IsExpanded = true };
        
        var result = converter.Convert(node, typeof(string), null!, null!);
        
        Assert.Equal("📂", result);
    }

    [Fact]
    public void TreeNodeIconConverter_ReadOnlyFile_ReturnsLockIcon()
    {
        var converter = new TreeNodeIconConverter();
        var entry = new VsixEntry("[Content_Types].xml", 100);
        var node = new TreeNodeViewModel("[Content_Types].xml", isFolder: false, entry: entry);
        
        var result = converter.Convert(node, typeof(string), null!, null!);
        
        Assert.Equal("🔒", result);
    }

    [Theory]
    [InlineData(".xml", "📋")]
    [InlineData(".json", "📋")]
    [InlineData(".cs", "🔷")]
    [InlineData(".vb", "🔷")]
    [InlineData(".js", "🟡")]
    [InlineData(".ts", "🔵")]
    [InlineData(".html", "🌐")]
    [InlineData(".css", "🎨")]
    [InlineData(".md", "📝")]
    [InlineData(".txt", "📝")]
    [InlineData(".png", "🖼")]
    [InlineData(".dll", "⚙")]
    [InlineData(".vsixmanifest", "📦")]
    public void TreeNodeIconConverter_ReturnsCorrectIconForExtension(string extension, string expectedIcon)
    {
        var converter = new TreeNodeIconConverter();
        var entry = new VsixEntry($"file{extension}", 100);
        var node = new TreeNodeViewModel($"file{extension}", isFolder: false, entry: entry);
        
        var result = converter.Convert(node, typeof(string), null!, null!);
        
        Assert.Equal(expectedIcon, result);
    }

    [Fact]
    public void TreeNodeIconConverter_UnknownExtension_ReturnsDefaultIcon()
    {
        var converter = new TreeNodeIconConverter();
        var entry = new VsixEntry("file.xyz", 100);
        var node = new TreeNodeViewModel("file.xyz", isFolder: false, entry: entry);
        
        var result = converter.Convert(node, typeof(string), null!, null!);
        
        Assert.Equal("📄", result);
    }

    [Fact]
    public void TreeNodeIconConverter_NullValue_ReturnsDefaultIcon()
    {
        var converter = new TreeNodeIconConverter();
        
        var result = converter.Convert(null!, typeof(string), null!, null!);
        
        Assert.Equal("📄", result);
    }
}
