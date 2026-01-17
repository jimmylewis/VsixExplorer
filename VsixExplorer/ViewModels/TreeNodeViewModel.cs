using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using VsixExplorer.Models;

namespace VsixExplorer.ViewModels;

/// <summary>
/// Represents a node in the file tree hierarchy (folder or file).
/// </summary>
public class TreeNodeViewModel : INotifyPropertyChanged
{
    private bool _isExpanded;
    private bool _isSelected;

    public TreeNodeViewModel(string name, bool isFolder, VsixEntry? entry = null)
    {
        Name = name;
        IsFolder = isFolder;
        Entry = entry;
        Children = [];
    }

    public string Name { get; }
    public bool IsFolder { get; }
    public VsixEntry? Entry { get; }
    public ObservableCollection<TreeNodeViewModel> Children { get; }
    public TreeNodeViewModel? Parent { get; set; }

    public string FullPath
    {
        get
        {
            if (Parent == null)
                return Name;
            var parentPath = Parent.FullPath;
            return string.IsNullOrEmpty(parentPath) ? Name : $"{parentPath}/{Name}";
        }
    }

    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetField(ref _isExpanded, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetField(ref _isSelected, value);
    }

    public bool CanEdit => Entry?.CanEdit ?? false;
    public bool IsReadOnly => Entry?.IsReadOnly ?? false;

    /// <summary>
    /// Builds a hierarchical tree from a flat list of VSIX entries.
    /// </summary>
    public static ObservableCollection<TreeNodeViewModel> BuildTree(IEnumerable<VsixEntry> entries)
    {
        var root = new TreeNodeViewModel("", true);
        
        foreach (var entry in entries.OrderBy(e => e.Path))
        {
            var parts = entry.Path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            var currentNode = root;

            for (int i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                var isLastPart = i == parts.Length - 1;
                var existingChild = currentNode.Children.FirstOrDefault(c => c.Name == part);

                if (existingChild != null)
                {
                    currentNode = existingChild;
                }
                else
                {
                    var newNode = new TreeNodeViewModel(
                        part,
                        isFolder: !isLastPart || entry.IsDirectory,
                        entry: isLastPart ? entry : null)
                    {
                        Parent = currentNode
                    };
                    
                    // Insert in sorted order (folders first, then alphabetically)
                    InsertSorted(currentNode.Children, newNode);
                    currentNode = newNode;
                }
            }
        }

        return root.Children;
    }

    private static void InsertSorted(ObservableCollection<TreeNodeViewModel> children, TreeNodeViewModel node)
    {
        int index = 0;
        foreach (var child in children)
        {
            // Folders come before files
            if (node.IsFolder && !child.IsFolder)
                break;
            if (!node.IsFolder && child.IsFolder)
            {
                index++;
                continue;
            }
            
            // Alphabetical within same type
            if (string.Compare(node.Name, child.Name, StringComparison.OrdinalIgnoreCase) < 0)
                break;
            
            index++;
        }
        children.Insert(index, node);
    }

    /// <summary>
    /// Recursively expands all parent nodes to make this node visible.
    /// </summary>
    public void ExpandToRoot()
    {
        var current = Parent;
        while (current != null)
        {
            current.IsExpanded = true;
            current = current.Parent;
        }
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
