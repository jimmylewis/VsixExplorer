using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;

namespace VsixExplorer.Models;

/// <summary>
/// Represents a single entry (file) within a VSIX package.
/// </summary>
public class VsixEntry : INotifyPropertyChanged
{
    private string _textContent = string.Empty;
    private bool _isModified;

    // File extensions considered as text files
    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".xml", ".json", ".md", ".yml", ".yaml",
        ".cs", ".vb", ".fs", ".js", ".ts", ".jsx", ".tsx",
        ".html", ".htm", ".css", ".scss", ".less",
        ".config", ".props", ".targets", ".csproj", ".vbproj", ".fsproj",
        ".vsixmanifest", ".vsomanifest", ".pkgdef", ".vsct",
        ".ps1", ".psm1", ".psd1", ".sh", ".bat", ".cmd",
        ".gitignore", ".gitattributes", ".editorconfig",
        ".sln", ".suo", ".user",
        ".resx", ".xaml", ".axaml",
        ".csv", ".tsv", ".log",
        ".sql", ".graphql",
        ".dockerfile", ".dockerignore",
        ".env", ".ini", ".toml",
        ".rst", ".asciidoc", ".adoc"
    };

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".bmp", ".gif", ".ico", ".jpg", ".jpeg", ".png", ".tif", ".tiff"
    };

    // Files that should be read-only (OPC spec files)
    private static readonly HashSet<string> ReadOnlyFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        "[Content_Types].xml",
        "_rels/.rels"
    };

    public VsixEntry(string path, long size)
    {
        Path = path;
        Size = size;
        Name = System.IO.Path.GetFileName(path);
        Extension = System.IO.Path.GetExtension(path);
        IsDirectory = string.IsNullOrEmpty(Name) || path.EndsWith('/');
        IsTextFile = !IsDirectory &&
            (IsTextExtension(Extension) || string.Equals(Name, "LICENSE", StringComparison.OrdinalIgnoreCase));
        IsImageFile = !IsDirectory && ImageExtensions.Contains(Extension);
        IsReadOnly = IsReadOnlyFile(path);
    }

    public string Path { get; }
    public string Name { get; }
    public string Extension { get; }
    public long Size { get; }
    public bool IsDirectory { get; }
    public bool IsTextFile { get; }
    public bool IsImageFile { get; }
    public bool IsReadOnly { get; }

    public bool IsModified
    {
        get => _isModified;
        private set => SetField(ref _isModified, value);
    }

    public string TextContent
    {
        get => _textContent;
        set
        {
            if (IsReadOnly)
                throw new InvalidOperationException($"Cannot modify read-only file: {Path}");

            if (SetField(ref _textContent, value))
            {
                IsModified = true;
            }
        }
    }

    /// <summary>
    /// Sets the text content for initial loading, bypassing the read-only check.
    /// This allows read-only files to be viewed but not edited by the user.
    /// </summary>
    internal void LoadTextContent(string content)
    {
        _textContent = content;
        OnPropertyChanged(nameof(TextContent));
        // Don't set IsModified - this is initial load, not user edit
    }

    public bool CanEdit => IsTextFile && !IsReadOnly;

    public string SizeDisplay => FormatSize(Size);

    public void MarkSaved()
    {
        IsModified = false;
    }

    private static bool IsTextExtension(string extension)
    {
        if (string.IsNullOrEmpty(extension))
            return false;
        return TextExtensions.Contains(extension);
    }

    private static bool IsReadOnlyFile(string path)
    {
        // Check exact matches
        if (ReadOnlyFiles.Contains(path))
            return true;

        // Check if it's in _rels folder (relationship files)
        var normalizedPath = path.Replace('\\', '/');
        if (normalizedPath.Contains("/_rels/") || normalizedPath.StartsWith("_rels/"))
        {
            if (normalizedPath.EndsWith(".rels", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static string FormatSize(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB"];
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
