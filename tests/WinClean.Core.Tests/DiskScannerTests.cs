using System.Globalization;
using WinClean.Core;

namespace WinClean.Core.Tests;

public sealed class DiskScannerTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "winclean-tests-" + Guid.NewGuid().ToString("N"));

    public DiskScannerTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch { /* best effort */ }
    }

    private void WriteFile(string relativePath, int size)
    {
        string path = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[size]);
    }

    [Fact]
    public async Task Totals_include_all_nested_files()
    {
        WriteFile("a.bin", 100);
        WriteFile("Docs/b.bin", 1_000);
        WriteFile("Docs/Old/c.bin", 10_000);
        WriteFile("Media/d.bin", 50_000);
        Directory.CreateDirectory(Path.Combine(_root, "Empty"));

        var root = await new DiskScanner().ScanAsync(_root);

        Assert.Equal(61_100, root.TotalSize);
        Assert.Equal(4, root.TotalFileCount);
        Assert.Equal(100, root.OwnFilesSize);

        var docs = root.Children.Single(c => c.Name == "Docs");
        Assert.Equal(11_000, docs.TotalSize);
        Assert.Equal(10_000, docs.Children.Single().TotalSize);
        Assert.Same(root, docs.Parent);
    }

    [Fact]
    public async Task Children_are_sorted_largest_first()
    {
        WriteFile("Small/x.bin", 10);
        WriteFile("Big/x.bin", 5_000);
        WriteFile("Medium/x.bin", 500);

        var root = await new DiskScanner().ScanAsync(_root);

        Assert.Equal(new[] { "Big", "Medium", "Small" }, root.Children.Select(c => c.Name));
    }

    [Fact]
    public async Task ListEntries_mixes_folders_and_files_by_size()
    {
        WriteFile("big-file.bin", 9_000);
        WriteFile("Folder/inner.bin", 3_000);
        WriteFile("small-file.bin", 1);

        var root = await new DiskScanner().ScanAsync(_root);
        var entries = DiskScanner.ListEntries(root);

        Assert.Equal(new[] { "big-file.bin", "Folder", "small-file.bin" }, entries.Select(e => e.Name));
        Assert.True(entries[1].IsFolder);
        Assert.Same(root.Children[0], entries[1].Folder);
    }

    [Fact]
    public async Task Progress_reports_final_totals()
    {
        WriteFile("one/a.bin", 10);
        WriteFile("two/b.bin", 20);
        ScanProgress last = default;
        var progress = new SyncProgress<ScanProgress>(p => last = p);

        await new DiskScanner().ScanAsync(_root, progress);

        Assert.Equal(2, last.FilesScanned);
        Assert.Equal(30, last.BytesScanned);
        Assert.Equal(3, last.FoldersScanned);
    }

    [Fact]
    public async Task Cancellation_stops_the_scan()
    {
        WriteFile("a/b.bin", 1);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new DiskScanner().ScanAsync(_root, null, cts.Token));
    }

    [Fact]
    public async Task Missing_folder_throws()
    {
        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => new DiskScanner().ScanAsync(Path.Combine(_root, "nope")));
    }

    [Theory]
    [InlineData(0, "0 bytes")]
    [InlineData(1, "1 byte")]
    [InlineData(1023, "1023 bytes")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(10L * 1024 * 1024 + 512 * 1024, "10.5 MB")]
    [InlineData(250L * 1024 * 1024 * 1024, "250 GB")]
    public void SizeFormatter_matches_explorer_style(long bytes, string expected)
    {
        Assert.Equal(expected, SizeFormatter.Format(bytes, CultureInfo.InvariantCulture));
    }

    /// <summary>IProgress that runs the callback inline, so the test sees the last report.</summary>
    private sealed class SyncProgress<T>(Action<T> handler) : IProgress<T>
    {
        public void Report(T value) => handler(value);
    }
}
