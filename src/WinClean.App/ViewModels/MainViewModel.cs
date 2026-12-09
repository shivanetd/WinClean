using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using WinClean.App.Infrastructure;
using WinClean.Core;

namespace WinClean.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    // Colour-blind-friendly palette for the stacked bar (Okabe–Ito), plus grey for "Other".
    private static readonly Brush[] Palette =
        new[] { "#0072B2", "#E69F00", "#009E73", "#CC79A7", "#56B4E9", "#D55E00" }
            .Select(c => Freeze(new SolidColorBrush((Color)ColorConverter.ConvertFromString(c))))
            .ToArray();
    private static readonly Brush OtherBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x9E, 0x9E, 0x9E)));

    private CancellationTokenSource? _cts;
    private FolderNode? _root;
    private FolderNode? _current;
    private DriveViewModel? _selectedDrive;
    private bool _isScanning;
    private string _status = "Pick a drive or folder and press Scan.";
    private EntryViewModel? _selectedEntry;

    public MainViewModel()
    {
        Drives = new ObservableCollection<DriveViewModel>(DriveViewModel.GetReadyDrives());
        _selectedDrive = Drives.FirstOrDefault();

        ScanDriveCommand = new RelayCommand(() => _ = ScanAsync(SelectedDrive!.RootPath), () => !IsScanning && SelectedDrive is not null);
        ScanFolderCommand = new RelayCommand(PickAndScanFolder, () => !IsScanning);
        CancelCommand = new RelayCommand(() => _cts?.Cancel(), () => IsScanning);
        RescanCommand = new RelayCommand(() => _ = ScanAsync(_current!.FullPath), () => !IsScanning && _current is not null);
        UpCommand = new RelayCommand(() => NavigateTo(_current!.Parent), () => _current?.Parent is not null);
        NavigateCommand = new RelayCommand(p => NavigateTo(p as FolderNode));
        OpenCommand = new RelayCommand(p => Open(p as EntryViewModel ?? SelectedEntry));
        ShowInExplorerCommand = new RelayCommand(p => ShowInExplorer(p as EntryViewModel ?? SelectedEntry));
        CopyPathCommand = new RelayCommand(p => { if ((p as EntryViewModel ?? SelectedEntry) is { } e) Clipboard.SetText(e.FullPath); });
    }

    public ObservableCollection<DriveViewModel> Drives { get; }
    public ObservableCollection<FolderNode> Breadcrumbs { get; } = new();
    public ObservableCollection<EntryViewModel> Entries { get; } = new();
    public ObservableCollection<BarSegment> Segments { get; } = new();

    public ICommand ScanDriveCommand { get; }
    public ICommand ScanFolderCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand RescanCommand { get; }
    public ICommand UpCommand { get; }
    public ICommand NavigateCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand ShowInExplorerCommand { get; }
    public ICommand CopyPathCommand { get; }

    public DriveViewModel? SelectedDrive
    {
        get => _selectedDrive;
        set => SetProperty(ref _selectedDrive, value);
    }

    public EntryViewModel? SelectedEntry
    {
        get => _selectedEntry;
        set => SetProperty(ref _selectedEntry, value);
    }

    public bool IsScanning
    {
        get => _isScanning;
        private set
        {
            if (SetProperty(ref _isScanning, value)) CommandManager.InvalidateRequerySuggested();
        }
    }

    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public bool HasResults => _current is not null;
    public string CurrentTitle => _current?.Name ?? "";
    public string CurrentSummary => _current is null ? "" :
        $"{SizeFormatter.Format(_current.TotalSize)} · {_current.TotalFileCount:N0} files · {_current.Children.Count:N0} folders" +
        (_current.IsIncomplete ? " · some folders couldn't be read" : "");

    private async Task ScanAsync(string path)
    {
        _cts = new CancellationTokenSource();
        IsScanning = true;
        var started = Stopwatch.StartNew();
        var progress = new Progress<ScanProgress>(p =>
            Status = $"Scanning… {p.FilesScanned:N0} files, {SizeFormatter.Format(p.BytesScanned)} — {p.CurrentPath}");

        try
        {
            _root = await new DiskScanner().ScanAsync(path, progress, _cts.Token);
            NavigateTo(_root);
            Status = $"Scanned {_root.FullPath} in {started.Elapsed.TotalSeconds:0.0}s.";
        }
        catch (OperationCanceledException)
        {
            Status = "Scan cancelled.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Status = $"Couldn't scan {path}: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
            _cts.Dispose();
            _cts = null;
        }
    }

    private void PickAndScanFolder()
    {
        var dialog = new OpenFolderDialog { Title = "Choose a folder to scan" };
        if (dialog.ShowDialog() == true)
            _ = ScanAsync(dialog.FolderName);
    }

    private void NavigateTo(FolderNode? folder)
    {
        if (folder is null) return;
        _current = folder;

        Breadcrumbs.Clear();
        for (var n = folder; n is not null; n = n.Parent)
            Breadcrumbs.Insert(0, n);

        Entries.Clear();
        foreach (var entry in DiskScanner.ListEntries(folder))
            Entries.Add(new EntryViewModel(entry, folder.TotalSize));

        BuildSegments();

        OnPropertyChanged(nameof(HasResults));
        OnPropertyChanged(nameof(CurrentTitle));
        OnPropertyChanged(nameof(CurrentSummary));
        CommandManager.InvalidateRequerySuggested();
    }

    private void BuildSegments()
    {
        Segments.Clear();
        if (_current is null || _current.TotalSize == 0) return;

        var top = Entries.Take(Palette.Length).Where(e => e.Size > 0).ToList();
        for (int i = 0; i < top.Count; i++)
            Segments.Add(new BarSegment(top[i].Name, top[i].SizeText, top[i].Size, Palette[i]));

        long rest = _current.TotalSize - top.Sum(e => e.Size);
        if (rest > 0)
            Segments.Add(new BarSegment("Other", SizeFormatter.Format(rest), rest, OtherBrush));
    }

    private void Open(EntryViewModel? entry)
    {
        if (entry?.Entry.Folder is { } folder)
            NavigateTo(folder);
    }

    private static void ShowInExplorer(EntryViewModel? entry)
    {
        if (entry is null) return;
        // Opens Explorer with the item selected. Read-only: WinClean never deletes anything itself.
        Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{entry.FullPath}\"") { UseShellExecute = true });
    }

    private static Brush Freeze(Brush b)
    {
        b.Freeze();
        return b;
    }
}
