using System.IO.Enumeration;

namespace WinClean.Core;

/// <summary>
/// Scans a folder tree and builds a <see cref="FolderNode"/> tree with sizes.
/// Read-only: it never changes anything on disk.
/// </summary>
/// <remarks>
/// Uses <see cref="FileSystemEnumerable{TResult}"/>, which on Windows reads directory
/// entries in large batches (NtQueryDirectoryFile) and gets file sizes without opening
/// each file. Top-level subtrees are scanned in parallel. Reparse points (junctions,
/// symlinks, OneDrive placeholders that are links) are skipped so nothing is counted
/// twice and the scan never loops.
/// </remarks>
public sealed class DiskScanner
{
    private const int ParallelDepth = 2;

    private long _files;
    private long _folders;
    private long _bytes;
    private string? _currentPath;

    private static readonly EnumerationOptions Options = new()
    {
        RecurseSubdirectories = false,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
        ReturnSpecialDirectories = false,
        BufferSize = 64 * 1024,
    };

    public Task<FolderNode> ScanAsync(string rootPath, IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
        string fullPath = Path.GetFullPath(rootPath);
        if (!Directory.Exists(fullPath))
            throw new DirectoryNotFoundException(fullPath);

        _files = _folders = _bytes = 0;
        _currentPath = fullPath;

        return Task.Run(async () =>
        {
            var root = new FolderNode(DisplayName(fullPath), fullPath, null);

            using var timer = progress is null ? null : new PeriodicTimer(TimeSpan.FromMilliseconds(150));
            Task reporter = timer is null ? Task.CompletedTask : ReportLoopAsync(timer, progress!, cancellationToken);
            try
            {
                ScanFolder(root, 0, cancellationToken);
            }
            finally
            {
                timer?.Dispose();
                try { await reporter.ConfigureAwait(false); } catch (OperationCanceledException) { }
            }

            progress?.Report(Snapshot());
            return root;
        }, cancellationToken);
    }

    private async Task ReportLoopAsync(PeriodicTimer timer, IProgress<ScanProgress> progress, CancellationToken ct)
    {
        while (await timer.WaitForNextTickAsync(ct).ConfigureAwait(false))
            progress.Report(Snapshot());
    }

    private ScanProgress Snapshot() =>
        new(Interlocked.Read(ref _files), Interlocked.Read(ref _folders), Interlocked.Read(ref _bytes), Volatile.Read(ref _currentPath));

    private void ScanFolder(FolderNode node, int depth, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Volatile.Write(ref _currentPath, node.FullPath);
        Interlocked.Increment(ref _folders);

        long filesSize = 0, fileCount = 0;
        try
        {
            var entries = new FileSystemEnumerable<(string Name, bool IsDir, long Length)>(
                node.FullPath,
                static (ref FileSystemEntry e) => (e.FileName.ToString(), e.IsDirectory, e.IsDirectory ? 0 : e.Length),
                Options);

            foreach (var (name, isDir, length) in entries)
            {
                if (isDir)
                {
                    node.AddChild(new FolderNode(name, Path.Join(node.FullPath, name), node));
                }
                else
                {
                    filesSize += length;
                    fileCount++;
                }
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            node.IsIncomplete = true;
        }

        Interlocked.Add(ref _files, fileCount);
        Interlocked.Add(ref _bytes, filesSize);
        node.OwnFilesSize = filesSize;
        node.OwnFileCount = fileCount;

        if (depth < ParallelDepth && node.Children.Count > 1)
        {
            Parallel.ForEach(node.Children, new ParallelOptions { CancellationToken = ct },
                child => ScanFolder(child, depth + 1, ct));
        }
        else
        {
            foreach (var child in node.Children)
                ScanFolder(child, depth + 1, ct);
        }

        long total = filesSize, totalFiles = fileCount;
        foreach (var child in node.Children)
        {
            total += child.TotalSize;
            totalFiles += child.TotalFileCount;
            if (child.IsIncomplete) node.IsIncomplete = true;
        }
        node.TotalSize = total;
        node.TotalFileCount = totalFiles;
        node.SortChildrenBySize();
    }

    /// <summary>
    /// Lists what is directly inside a scanned folder: its subfolders (sizes from the scan)
    /// and its files (read fresh from disk), largest first.
    /// </summary>
    public static IReadOnlyList<DirectoryEntry> ListEntries(FolderNode folder)
    {
        var list = new List<DirectoryEntry>(folder.Children.Count + 16);
        foreach (var child in folder.Children)
            list.Add(new DirectoryEntry(child.Name, child.FullPath, child.TotalSize, true, child.TotalFileCount, child));

        try
        {
            var files = new FileSystemEnumerable<DirectoryEntry>(
                folder.FullPath,
                static (ref FileSystemEntry e) => new DirectoryEntry(e.FileName.ToString(), e.ToFullPath(), e.Length, false, 1, null),
                Options)
            {
                ShouldIncludePredicate = static (ref FileSystemEntry e) => !e.IsDirectory,
            };
            list.AddRange(files);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            // Folder changed or became unreadable since the scan; show what we have.
        }

        list.Sort(static (a, b) => b.Size.CompareTo(a.Size));
        return list;
    }

    private static string DisplayName(string fullPath)
    {
        string trimmed = Path.TrimEndingDirectorySeparator(fullPath);
        string name = Path.GetFileName(trimmed);
        return string.IsNullOrEmpty(name) ? fullPath : name;
    }
}
