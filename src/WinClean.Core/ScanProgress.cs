namespace WinClean.Core;

public readonly record struct ScanProgress(long FilesScanned, long FoldersScanned, long BytesScanned, string? CurrentPath);
