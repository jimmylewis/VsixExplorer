using System.Globalization;
using System.Windows;
using System.Windows.Data;
using VsixExplorer.ViewModels;

namespace VsixExplorer.Converters;

/// <summary>
/// Converts a TreeNodeViewModel to an appropriate icon character.
/// </summary>
public class NodeIconConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string name)
            return "📄";

        // Check for folder (this is a name-based check, actual folder detection happens in binding)
        // We'll use the DataContext in XAML to check IsFolder
        return "📄"; // Default, will be overridden by multi-binding if needed
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converts a TreeNodeViewModel to an appropriate icon based on type and name.
/// </summary>
public class TreeNodeIconConverter : IValueConverter
{
    private static readonly Dictionary<string, string> ExtensionIcons = new(StringComparer.OrdinalIgnoreCase)
    {
        { ".xml", "📋" },
        { ".json", "📋" },
        { ".vsixmanifest", "📦" },
        { ".cs", "🔷" },
        { ".vb", "🔷" },
        { ".fs", "🔷" },
        { ".js", "🟡" },
        { ".ts", "🔵" },
        { ".html", "🌐" },
        { ".css", "🎨" },
        { ".md", "📝" },
        { ".txt", "📝" },
        { ".png", "🖼" },
        { ".jpg", "🖼" },
        { ".jpeg", "🖼" },
        { ".gif", "🖼" },
        { ".ico", "🖼" },
        { ".dll", "⚙" },
        { ".exe", "⚙" },
        { ".pkgdef", "⚙" },
        { ".vsct", "📜" },
    };

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not TreeNodeViewModel node)
            return "📄";

        if (node.IsFolder)
            return node.IsExpanded ? "📂" : "📁";

        if (node.IsReadOnly)
            return "🔒";

        var extension = System.IO.Path.GetExtension(node.Name);
        if (ExtensionIcons.TryGetValue(extension, out var icon))
            return icon;

        return "📄";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converts boolean to Visibility (true = Visible, false = Collapsed).
/// </summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is Visibility.Visible;
    }
}

/// <summary>
/// Converts boolean to Visibility (true = Collapsed, false = Visible).
/// </summary>
public class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is Visibility.Collapsed;
    }
}
