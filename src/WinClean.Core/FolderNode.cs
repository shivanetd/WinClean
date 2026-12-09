namespace WinClean.Core;

/// <summary>
/// One folder in a scanned tree. Only folders are kept in memory; the files of a
/// folder are summarised (count and total size) and listed on demand when the user
/// opens that folder, which keeps memory low on drives with millions of files.
/// </summary>
public sealed class FolderNode
{
    private readonly List<FolderNode> _children = new();

    public FolderNode(string name, string fullPath, FolderNode? parent)
    {
        Name = name;
        FullPath = fullPath;
        Parent = parent;
    }

    public string Name { get; }
    public string FullPath { get; }
    public FolderNode? Parent { get; }
    public IReadOnlyList<FolderNode> Children => _children;

    /// <summary>Total size of files directly inside this folder (not in subfolders).</summary>
    public long OwnFilesSize { get; internal set; }

    /// <summary>Number of files directly inside this folder.</summary>
    public long OwnFileCount { get; internal set; }

    /// <summary>Total size of this folder and everything under it.</summary>
    public long TotalSize { get; internal set; }

    /// <summary>Number of files in this folder and everything under it.</summary>
    public long TotalFileCount { get; internal set; }

    /// <summary>True when the folder (or part of it) could not be read, e.g. access denied.</summary>
    public bool IsIncomplete { get; internal set; }

    internal void AddChild(FolderNode child) => _children.Add(child);

    internal void SortChildrenBySize() =>
        _children.Sort(static (a, b) => b.TotalSize.CompareTo(a.TotalSize));

    public override string ToString() => $"{FullPath} ({SizeFormatter.Format(TotalSize)})";
}
