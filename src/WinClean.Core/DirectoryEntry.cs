namespace WinClean.Core;

/// <summary>A row in the drill-down list: either a subfolder or a file of the current folder.</summary>
public sealed record DirectoryEntry(string Name, string FullPath, long Size, bool IsFolder, long FileCount, FolderNode? Folder);
