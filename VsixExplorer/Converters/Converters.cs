using System.Globalization;
using System.Windows;
using System.Windows.Data;
using VsixExplorer.ViewModels;

namespace VsixExplorer.Converters;

/// <summary>
/// Converts a TreeNodeViewModel to an appropriate icon based on type, extension, and editability.
/// </summary>
public class TreeNodeIconConverter : IValueConverter
{
    private static readonly Dictionary<string, string> ExtensionIcons = new(StringComparer.OrdinalIgnoreCase)
    {
        // Markup/Data files
        { ".xml", "📋" },
        { ".json", "📋" },
        { ".yml", "📋" },
        { ".yaml", "📋" },

        // VSIX/Azure DevOps extension specific
        { ".vsixmanifest", "📦" },
        { ".vsomanifest", "📦" },
        { ".pkgdef", "⚙️" },
        { ".vsct", "🎛️" },

        // Code files - compiled .NET languages
        { ".cs", "🔩" },
        { ".vb", "🔩" },
        { ".fs", "🔩" },

        // Script files
        { ".js", "📜" },
        { ".jsx", "📜" },
        { ".ts", "📘" },
        { ".tsx", "📘" },
        { ".ps1", "📜" },
        { ".psm1", "📜" },
        { ".sh", "📜" },
        { ".bat", "📜" },
        { ".cmd", "📜" },

        // Web files
        { ".html", "🌐" },
        { ".htm", "🌐" },
        { ".css", "🎨" },
        { ".scss", "🎨" },

        // Documentation
        { ".md", "📝" },
        { ".txt", "📝" },
        { ".rst", "📝" },

        // Images
        { ".png", "🖼️" },
        { ".jpg", "🖼️" },
        { ".jpeg", "🖼️" },
        { ".gif", "🖼️" },
        { ".ico", "🖼️" },
        { ".svg", "🖼️" },
        { ".bmp", "🖼️" },

        // Binaries
        { ".dll", "⚙️" },
        { ".exe", "⚙️" },
        { ".pdb", "🔧" },

        // Archives
        { ".zip", "📦" },
        { ".nupkg", "📦" },

        // Config
        { ".config", "⚙️" },
        { ".csproj", "📐" },
        { ".props", "📐" },
        { ".targets", "📐" },
    };

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not TreeNodeViewModel node)
            return "📄";

        // Folders
        if (node.IsFolder)
            return node.IsExpanded ? "📂" : "📁";

        // Read-only OPC files
        if (node.IsReadOnly)
            return "🔒";

        // Check extension-specific icons first
        var extension = System.IO.Path.GetExtension(node.Name);
        if (!string.IsNullOrEmpty(extension) && ExtensionIcons.TryGetValue(extension, out var icon))
            return icon;

        // Distinguish text vs binary based on CanEdit
        if (node.Entry != null)
        {
            if (node.Entry.IsTextFile)
                return "📄"; // Text file (editable)
            else
                return "📎"; // Binary file (not editable)
        }

                return "📄";
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            {
                throw new NotImplementedException();
            }
        }

        /// <summary>
        /// Legacy converter - redirects to TreeNodeIconConverter behavior.
        /// </summary>
        public class NodeIconConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                // This converter receives the Name string, not the full node
                // Return a generic icon - the XAML should use TreeNodeIconConverter instead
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
