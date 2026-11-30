using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using VsixExplorer.Helpers;
using VsixExplorer.Models;

namespace VsixExplorer.ViewModels;

/// <summary>
/// Main view model for the VSIX Explorer application.
/// </summary>
public class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly VsixPackage _package = new();
    private TreeNodeViewModel? _selectedNode;
    private string _editorContent = string.Empty;
    private bool _isEditorReadOnly = true;
    private string _statusMessage = "Ready";
    private bool _disposed;
    private bool _isPrettyPrintEnabled;
    private bool _isPrettyPrintAvailable;
    private bool _isImagePreviewVisible;
    private ImageSource? _imagePreviewSource;
    private string? _originalContent;

    public MainViewModel()
    {
        OpenCommand = new RelayCommand(OpenPackage);
        SaveCommand = new RelayCommand(SavePackage, () => _package.IsOpen && _package.IsModified);
        SaveAsCommand = new RelayCommand(SavePackageAs, () => _package.IsOpen);
        CloseCommand = new RelayCommand(ClosePackage, () => _package.IsOpen);
        ExtractSelectedCommand = new RelayCommand(ExtractSelected, () => SelectedNode?.Entry != null);
        DeleteSelectedCommand = new RelayCommand(DeleteSelected, () => SelectedNode?.Entry != null && !SelectedNode.IsReadOnly);
        
        TreeNodes = [];
    }

    public ObservableCollection<TreeNodeViewModel> TreeNodes { get; }

    public TreeNodeViewModel? SelectedNode
    {
        get => _selectedNode;
        set
        {
            if (_selectedNode != value)
            {
                // Save current content if modified
                SaveCurrentEditorContent();
                
                _selectedNode = value;
                OnPropertyChanged();
                LoadSelectedNodeContent();
            }
        }
    }

    public string EditorContent
    {
        get => _editorContent;
        set
        {
            if (SetField(ref _editorContent, value) && _selectedNode?.Entry != null && !IsEditorReadOnly)
            {
                _selectedNode.Entry.TextContent = value;
                _package.MarkModified();
                UpdateTitle();
            }
        }
    }

    public bool IsEditorReadOnly
    {
        get => _isEditorReadOnly;
        private set => SetField(ref _isEditorReadOnly, value);
    }

    public bool IsPrettyPrintAvailable
    {
        get => _isPrettyPrintAvailable;
        private set => SetField(ref _isPrettyPrintAvailable, value);
    }

    public bool IsPrettyPrintEnabled
    {
        get => _isPrettyPrintEnabled;
        set
        {
            if (SetField(ref _isPrettyPrintEnabled, value))
            {
                ApplyPrettyPrint();
            }
        }
    }

    public bool IsImagePreviewVisible
    {
        get => _isImagePreviewVisible;
        private set => SetField(ref _isImagePreviewVisible, value);
    }

    public ImageSource? ImagePreviewSource
    {
        get => _imagePreviewSource;
        private set => SetField(ref _imagePreviewSource, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetField(ref _statusMessage, value);
    }

    public string WindowTitle
    {
        get
        {
            var title = "VSIX Explorer";
            if (_package.IsOpen && _package.FilePath != null)
            {
                var fileName = Path.GetFileName(_package.FilePath);
                title = $"{fileName}{(_package.IsModified ? "*" : "")} - VSIX Explorer";
            }
            return title;
        }
    }

    public bool IsPackageOpen => _package.IsOpen;

    public ICommand OpenCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand SaveAsCommand { get; }
    public ICommand CloseCommand { get; }
    public ICommand ExtractSelectedCommand { get; }
    public ICommand DeleteSelectedCommand { get; }

    private void OpenPackage()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "VSIX Files (*.vsix)|*.vsix|All Files (*.*)|*.*",
            Title = "Open VSIX Package"
        };

        if (dialog.ShowDialog() == true)
        {
            OpenPackage(dialog.FileName);
        }
    }

    public void OpenPackage(string filePath)
    {
        try
        {
            if (_package.IsModified)
            {
                var result = MessageBox.Show(
                    "Current package has unsaved changes. Save before opening a new package?",
                    "Unsaved Changes",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Cancel)
                    return;
                if (result == MessageBoxResult.Yes)
                    SavePackage();
            }

            _package.Open(filePath);
            RefreshTree();
            StatusMessage = $"Opened: {Path.GetFileName(filePath)}";
            UpdateTitle();
            OnPropertyChanged(nameof(IsPackageOpen));
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to open package: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            StatusMessage = "Failed to open package";
        }
    }

    private void SavePackage()
    {
        try
        {
            SaveCurrentEditorContent();
            _package.Save();
            StatusMessage = "Package saved";
            UpdateTitle();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to save package: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            StatusMessage = "Failed to save package";
        }
    }

    private void SavePackageAs()
    {
        var dialog = new SaveFileDialog
        {
            Filter = "VSIX Files (*.vsix)|*.vsix|All Files (*.*)|*.*",
            Title = "Save VSIX Package As",
            FileName = Path.GetFileName(_package.FilePath ?? "package.vsix")
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                SaveCurrentEditorContent();
                _package.Save(dialog.FileName);
                StatusMessage = $"Saved as: {Path.GetFileName(dialog.FileName)}";
                UpdateTitle();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save package: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusMessage = "Failed to save package";
            }
        }
    }

    private void ClosePackage()
    {
        if (_package.IsModified)
        {
            var result = MessageBox.Show(
                "Package has unsaved changes. Save before closing?",
                "Unsaved Changes",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Cancel)
                return;
            if (result == MessageBoxResult.Yes)
                SavePackage();
        }

        _package.Close();
        TreeNodes.Clear();
        EditorContent = string.Empty;
        IsEditorReadOnly = true;
        _selectedNode = null;
        StatusMessage = "Ready";
        UpdateTitle();
        OnPropertyChanged(nameof(IsPackageOpen));
        OnPropertyChanged(nameof(SelectedNode));
    }

    private void ExtractSelected()
    {
        if (SelectedNode?.Entry == null) return;

        var dialog = new SaveFileDialog
        {
            FileName = SelectedNode.Name,
            Title = "Extract File"
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                _package.ExtractFile(SelectedNode.Entry.Path, dialog.FileName);
                StatusMessage = $"Extracted: {SelectedNode.Name}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to extract file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void DeleteSelected()
    {
        if (SelectedNode?.Entry == null || SelectedNode.IsReadOnly) return;

        var result = MessageBox.Show(
            $"Are you sure you want to delete '{SelectedNode.Name}'?",
            "Confirm Delete",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            try
            {
                _package.RemoveFile(SelectedNode.Entry.Path);
                RefreshTree();
                StatusMessage = $"Deleted: {SelectedNode.Name}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to delete file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public void AddFiles(string[] filePaths, string targetFolder = "")
    {
        if (!_package.IsOpen) return;

        try
        {
            foreach (var filePath in filePaths)
            {
                var fileName = Path.GetFileName(filePath);
                var entryPath = string.IsNullOrEmpty(targetFolder)
                    ? fileName
                    : $"{targetFolder}/{fileName}";

                _package.AddFile(filePath, entryPath);
                StatusMessage = $"Added: {fileName}";
            }

            RefreshTree();
            UpdateTitle();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to add file(s): {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public void ExtractToFolder(VsixEntry entry, string destinationFolder)
    {
        try
        {
            var destPath = Path.Combine(destinationFolder, entry.Name);
            _package.ExtractFile(entry.Path, destPath);
            StatusMessage = $"Extracted: {entry.Name}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to extract file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadSelectedNodeContent()
    {
        if (_selectedNode?.Entry == null)
        {
            ImagePreviewSource = null;
            IsImagePreviewVisible = false;
            EditorContent = string.Empty;
            IsEditorReadOnly = true;
            IsPrettyPrintAvailable = false;
            _isPrettyPrintEnabled = false;
            OnPropertyChanged(nameof(IsPrettyPrintEnabled));
            _originalContent = null;
            return;
        }

        var entry = _selectedNode.Entry;
        ImagePreviewSource = null;
        IsImagePreviewVisible = false;

        // Check if pretty-print is available for this file type
        IsPrettyPrintAvailable = entry.IsTextFile && ContentFormatter.SupportsPrettyPrint(entry.Extension);

        // Reset pretty-print state when switching files
        _isPrettyPrintEnabled = false;
        OnPropertyChanged(nameof(IsPrettyPrintEnabled));
        _originalContent = null;

        if (entry.IsTextFile)
        {
            _editorContent = entry.TextContent;
            OnPropertyChanged(nameof(EditorContent));
            IsEditorReadOnly = entry.IsReadOnly;

            if (entry.IsReadOnly)
            {
                StatusMessage = $"{entry.Name} (Read-only: OPC specification file)";
            }
            else
            {
                StatusMessage = $"{entry.Name} ({entry.SizeDisplay})";
            }
        }
        else if (entry.IsImageFile && TryLoadImagePreview(entry))
        {
            EditorContent = string.Empty;
            IsEditorReadOnly = true;
            IsImagePreviewVisible = true;
            StatusMessage = $"{entry.Name} ({entry.SizeDisplay})";
        }
        else
        {
            EditorContent = $"[Binary file: {entry.SizeDisplay}]\n\nThis file cannot be edited as text.";
            IsEditorReadOnly = true;
            StatusMessage = $"{entry.Name} (Binary, {entry.SizeDisplay})";
        }
    }

    private bool TryLoadImagePreview(VsixEntry entry)
    {
        try
        {
            using var stream = new MemoryStream(_package.GetEntryBytes(entry.Path));
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 1600;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            ImagePreviewSource = image;
            return true;
        }
        catch (Exception ex) when (
            ex is FileFormatException or NotSupportedException or InvalidOperationException or ArgumentException)
        {
            return false;
        }
    }

    private void ApplyPrettyPrint()
    {
        if (_selectedNode?.Entry == null || !IsPrettyPrintAvailable)
            return;

        var entry = _selectedNode.Entry;

        if (_isPrettyPrintEnabled)
        {
            // Store original content before pretty-printing
            _originalContent = _editorContent;

            // Apply pretty-print formatting
            var formatted = ContentFormatter.PrettyPrint(_editorContent, entry.Extension);
            _editorContent = formatted;
            OnPropertyChanged(nameof(EditorContent));
        }
        else
        {
            // Revert to original content if we have it
            if (_originalContent != null)
            {
                _editorContent = _originalContent;
                OnPropertyChanged(nameof(EditorContent));
                _originalContent = null;
            }
        }
    }

    private void SaveCurrentEditorContent()
    {
        if (_selectedNode?.Entry != null && _selectedNode.Entry.CanEdit)
        {
            _selectedNode.Entry.TextContent = _editorContent;
        }
    }

    private void RefreshTree()
    {
        TreeNodes.Clear();
        foreach (var node in TreeNodeViewModel.BuildTree(_package.Entries))
        {
            TreeNodes.Add(node);
        }
    }

    private void UpdateTitle()
    {
        OnPropertyChanged(nameof(WindowTitle));
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _package.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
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
