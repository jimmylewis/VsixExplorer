using System.Collections.ObjectModel;
using System.IO;
using System.IO.Compression;

namespace VsixExplorer.Models;

/// <summary>
/// Represents a VSIX package (ZIP-based archive) that can be browsed and modified.
/// </summary>
public class VsixPackage : IDisposable
{
    private ZipArchive? _archive;
    private MemoryStream? _memoryStream;
    private bool _disposed;

    public string? FilePath { get; private set; }
    public ObservableCollection<VsixEntry> Entries { get; } = [];
    public bool IsModified { get; private set; }
    public bool IsOpen => _archive != null;

    /// <summary>
    /// Opens a VSIX file and loads its entries.
    /// </summary>
    public void Open(string filePath)
    {
        Close();

        FilePath = filePath;
        var fileBytes = File.ReadAllBytes(filePath);
        _memoryStream = new MemoryStream();
        _memoryStream.Write(fileBytes, 0, fileBytes.Length);
        _memoryStream.Position = 0;

        _archive = new ZipArchive(_memoryStream, ZipArchiveMode.Update, leaveOpen: true);
        LoadEntries();
        IsModified = false;
    }

    /// <summary>
    /// Saves the VSIX package to the specified path (or original path if not specified).
    /// </summary>
    public void Save(string? filePath = null)
    {
        if (_archive == null || _memoryStream == null)
            throw new InvalidOperationException("No package is currently open.");

        filePath ??= FilePath ?? throw new InvalidOperationException("No file path specified.");

        // Apply any pending content changes to the archive
        foreach (var entry in Entries.Where(e => e.IsModified && e.IsTextFile && !e.IsReadOnly))
        {
            var archiveEntry = _archive.GetEntry(entry.Path);
            if (archiveEntry != null)
            {
                using var stream = archiveEntry.Open();
                stream.SetLength(0);
                using var writer = new StreamWriter(stream);
                writer.Write(entry.TextContent);
            }
            entry.MarkSaved();
        }

        // Dispose archive to finalize changes to the memory stream
        _archive.Dispose();
        _memoryStream.Position = 0;

        // Write to file
        using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
        {
            _memoryStream.CopyTo(fileStream);
        }

        // Reopen the archive
        _memoryStream.Position = 0;
        _archive = new ZipArchive(_memoryStream, ZipArchiveMode.Update, leaveOpen: true);

        FilePath = filePath;
        IsModified = false;
    }

    /// <summary>
    /// Adds a file to the VSIX package.
    /// </summary>
    public VsixEntry AddFile(string externalFilePath, string entryPath)
    {
        if (_archive == null)
            throw new InvalidOperationException("No package is currently open.");

        // Normalize path separators
        entryPath = entryPath.Replace('\\', '/');

        // Get file size before adding
        var fileInfo = new FileInfo(externalFilePath);
        var fileSize = fileInfo.Length;

        // Remove existing entry if present
        var existing = _archive.GetEntry(entryPath);
        existing?.Delete();

        var archiveEntry = _archive.CreateEntryFromFile(externalFilePath, entryPath);
        var vsixEntry = CreateVsixEntryWithSize(archiveEntry, fileSize);

        // Remove old entry from collection if exists
        var oldEntry = Entries.FirstOrDefault(e => e.Path.Equals(entryPath, StringComparison.OrdinalIgnoreCase));
        if (oldEntry != null)
            Entries.Remove(oldEntry);

        Entries.Add(vsixEntry);
        IsModified = true;
        return vsixEntry;
    }

    /// <summary>
    /// Extracts a file from the VSIX package to an external location.
    /// </summary>
    public void ExtractFile(string entryPath, string destinationPath)
    {
        if (_archive == null)
            throw new InvalidOperationException("No package is currently open.");

        var entry = _archive.GetEntry(entryPath)
            ?? throw new FileNotFoundException($"Entry not found: {entryPath}");

        // Ensure directory exists
        var directory = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        entry.ExtractToFile(destinationPath, overwrite: true);
    }

    /// <summary>
    /// Removes a file from the VSIX package.
    /// </summary>
    public void RemoveFile(string entryPath)
    {
        if (_archive == null)
            throw new InvalidOperationException("No package is currently open.");

        var archiveEntry = _archive.GetEntry(entryPath);
        if (archiveEntry != null)
        {
            archiveEntry.Delete();
            var vsixEntry = Entries.FirstOrDefault(e => e.Path == entryPath);
            if (vsixEntry != null)
                Entries.Remove(vsixEntry);
            IsModified = true;
        }
    }

    /// <summary>
    /// Gets the binary content of an entry.
    /// </summary>
    public byte[] GetEntryBytes(string entryPath)
    {
        if (_archive == null)
            throw new InvalidOperationException("No package is currently open.");

        var entry = _archive.GetEntry(entryPath)
            ?? throw new FileNotFoundException($"Entry not found: {entryPath}");

        using var stream = entry.Open();
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }

    public void MarkModified()
    {
        IsModified = true;
    }

    public void Close()
    {
        _archive?.Dispose();
        _archive = null;
        _memoryStream?.Dispose();
        _memoryStream = null;
        Entries.Clear();
        FilePath = null;
        IsModified = false;
    }

    private void LoadEntries()
    {
        if (_archive == null) return;

        Entries.Clear();
        foreach (var entry in _archive.Entries)
            {
                Entries.Add(CreateVsixEntry(entry));
            }
        }

        private VsixEntry CreateVsixEntry(ZipArchiveEntry archiveEntry)
        {
            return CreateVsixEntryWithSize(archiveEntry, archiveEntry.Length);
        }

        private VsixEntry CreateVsixEntryWithSize(ZipArchiveEntry archiveEntry, long size)
        {
            var vsixEntry = new VsixEntry(archiveEntry.FullName, size);

            // Load text content for text files (including read-only for viewing)
            if (vsixEntry.IsTextFile)
            {
                using var stream = archiveEntry.Open();
                using var reader = new StreamReader(stream);
                var content = reader.ReadToEnd();

                if (vsixEntry.IsReadOnly)
                {
                    // Use internal method to load content for viewing without allowing edits
                    vsixEntry.LoadTextContent(content);
                }
                else
                {
                    vsixEntry.TextContent = content;
                }
            }

            return vsixEntry;
        }

    public void Dispose()
    {
        if (!_disposed)
        {
            Close();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
