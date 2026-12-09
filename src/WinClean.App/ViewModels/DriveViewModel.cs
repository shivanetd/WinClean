using WinClean.Core;

namespace WinClean.App.ViewModels;

public sealed class DriveViewModel
{
    public DriveViewModel(DriveInfo drive)
    {
        RootPath = drive.RootDirectory.FullName;
        string label = string.IsNullOrWhiteSpace(drive.VolumeLabel) ? "Local Disk" : drive.VolumeLabel;
        DisplayName = $"{label} ({drive.Name.TrimEnd('\\')})";
        TotalSize = drive.TotalSize;
        FreeSpace = drive.TotalFreeSpace;
    }

    public string RootPath { get; }
    public string DisplayName { get; }
    public long TotalSize { get; }
    public long FreeSpace { get; }
    public long UsedSpace => TotalSize - FreeSpace;
    public double UsedPercent => TotalSize > 0 ? UsedSpace * 100.0 / TotalSize : 0;
    public string Summary => $"{SizeFormatter.Format(FreeSpace)} free of {SizeFormatter.Format(TotalSize)}";

    public static IReadOnlyList<DriveViewModel> GetReadyDrives() =>
        DriveInfo.GetDrives()
            .Where(d => d.IsReady && d.DriveType is DriveType.Fixed or DriveType.Removable)
            .Select(d => new DriveViewModel(d))
            .ToList();
}
