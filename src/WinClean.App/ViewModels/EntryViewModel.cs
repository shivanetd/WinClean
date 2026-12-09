using WinClean.Core;

namespace WinClean.App.ViewModels;

/// <summary>One row in the drill-down list.</summary>
public sealed class EntryViewModel
{
    public EntryViewModel(DirectoryEntry entry, long parentTotal)
    {
        Entry = entry;
        Percent = parentTotal > 0 ? entry.Size * 100.0 / parentTotal : 0;
    }

    public DirectoryEntry Entry { get; }
    public string Name => Entry.Name;
    public string FullPath => Entry.FullPath;
    public bool IsFolder => Entry.IsFolder;
    public long Size => Entry.Size;
    public string SizeText => SizeFormatter.Format(Entry.Size);
    public double Percent { get; }
    public string PercentText => Percent >= 0.1 ? $"{Percent:0.#}%" : "<0.1%";

    public string Details => IsFolder
        ? (Entry.FileCount == 1 ? "1 file" : $"{Entry.FileCount:N0} files") + (Entry.Folder?.IsIncomplete == true ? " · some items unreadable" : "")
        : Path.GetExtension(Entry.Name).TrimStart('.').ToUpperInvariant() is { Length: > 0 } ext ? $"{ext} file" : "File";

    /// <summary>Segoe Fluent Icons glyph: folder or document.</summary>
    public string Icon => IsFolder ? "" : "";
}
