using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using VsixExplorer.Models;
using VsixExplorer.ViewModels;

namespace VsixExplorer;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private Point _dragStartPoint;
    private TreeViewItem? _draggedItem;

    public MainWindow()
    {
        InitializeComponent();
    }

    private MainViewModel ViewModel => (MainViewModel)DataContext;

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);

            if (files.Length == 1 && files[0].EndsWith(".vsix", StringComparison.OrdinalIgnoreCase))
            {
                // Open the VSIX file
                ViewModel.OpenPackage(files[0]);
            }
            else if (ViewModel.IsPackageOpen)
            {
                // Add files to the current package
                var targetFolder = GetDropTargetFolder(e);
                ViewModel.AddFiles(files, targetFolder);
            }
        }
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);

            if (files.Length == 1 && files[0].EndsWith(".vsix", StringComparison.OrdinalIgnoreCase))
            {
                e.Effects = DragDropEffects.Copy;
            }
            else if (ViewModel.IsPackageOpen)
            {
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
        e.Handled = true;
    }

    private string GetDropTargetFolder(DragEventArgs e)
    {
        // Try to determine target folder from drop position
        if (e.OriginalSource is DependencyObject source)
        {
            var treeViewItem = FindAncestor<TreeViewItem>(source);
            if (treeViewItem?.DataContext is TreeNodeViewModel node)
            {
                if (node.IsFolder)
                    return node.FullPath;
                else if (node.Parent != null)
                    return node.Parent.FullPath;
            }
        }
        return string.Empty;
    }

    private void TreeView_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(null);
        _draggedItem = FindAncestor<TreeViewItem>((DependencyObject)e.OriginalSource);
    }

    private void TreeView_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _draggedItem == null)
            return;

        var currentPosition = e.GetPosition(null);
        var diff = _dragStartPoint - currentPosition;

        // Check if we've moved enough to start a drag operation
        if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
        {
            if (_draggedItem.DataContext is TreeNodeViewModel node && node.Entry != null)
            {
                // Create a temporary file for the drag operation
                var tempPath = Path.Combine(Path.GetTempPath(), node.Name);

                try
                {
                    ViewModel.ExtractToFolder(node.Entry, Path.GetTempPath());

                    var dataObject = new DataObject();
                    dataObject.SetData(DataFormats.FileDrop, new[] { tempPath });

                    // Perform the drag operation (copy only, not move)
                    DragDrop.DoDragDrop(_draggedItem, dataObject, DragDropEffects.Copy);
                }
                catch
                {
                    // Ignore drag errors
                }
            }
        }
    }

    private void TreeViewItem_Selected(object sender, RoutedEventArgs e)
    {
        if (sender is TreeViewItem item && item.DataContext is TreeNodeViewModel node)
        {
            ViewModel.SelectedNode = node;
            e.Handled = true;
        }
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        ViewModel.Dispose();
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void About_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            "VSIX Explorer\n\n" +
            "A tool for browsing and editing VSIX extension packages.\n\n" +
            "Features:\n" +
            "• Browse VSIX contents in a tree view\n" +
            "• Edit text files directly\n" +
            "• Drag & drop files into or out of the package\n" +
            "• Supports VS, VS Code, and Azure DevOps extensions\n\n" +
            "Note: [Content_Types].xml and .rels files are read-only\n" +
            "as they are part of the OPC specification.",
            "About VSIX Explorer",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current != null)
        {
            if (current is T typed)
                return typed;
            current = System.Windows.Media.VisualTreeHelper.GetParent(current);
        }
        return null;
    }
}
