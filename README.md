# WinClean

**See what's using your disk space on Windows, folder by folder.**

WinClean is a free, open-source storage viewer for Windows 10 and 11. Pick a drive,
and it shows every folder sorted by size with a bar for its share of the space.
Double-click a folder to drill in and see what's inside it, just like the storage
view on a Mac.

## Principles

- **Read-only.** WinClean never deletes, moves or changes files. "Show in File Explorer"
  hands you over to Explorer if you decide to remove something yourself.
- **Offline.** No telemetry, no accounts, no network calls at all.
- **No admin needed.** It runs as a normal user. Folders you can't read are marked as
  incomplete instead of asking for elevated rights.
- **Small and auditable.** Plain C#, no third-party runtime dependencies.

## Features (v1)

- Scan any drive or folder, with live progress and cancel
- Drill-down list of subfolders and files, largest first, with size bars and percentages
- Breadcrumb navigation, Up button, Backspace to go up, Enter or double-click to open
- Mac-style stacked storage bar showing the biggest items in the current folder
- Follows the Windows light/dark theme (WPF Fluent theme)
- Skips junctions and symlinks so nothing is counted twice

## Build and run

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows.

```powershell
git clone <repo-url>
cd WinClean
dotnet run --project src/WinClean.App
```

Run the tests with `dotnet test`. Build a single portable exe with:

```powershell
dotnet publish src/WinClean.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish
```

## Project layout

| Path | What it is |
| --- | --- |
| `src/WinClean.Core` | Scanner and size model. No UI, cross-platform, fully unit-tested. |
| `src/WinClean.App` | The WPF desktop app (MVVM, no extra frameworks). |
| `tests/WinClean.Core.Tests` | xUnit tests for the scanner. |

## Roadmap

- Size on disk (compressed, sparse and cloud-only OneDrive files) next to logical size
- Much faster full-drive scans by reading the NTFS Master File Table when run as admin
- Treemap view
- File type breakdown (videos, photos, apps, system)
- Optional "Move to Recycle Bin" with confirmation
- Signed releases on GitHub and winget

## Contributing

Issues and pull requests are welcome. Please keep the app read-only by default and
avoid adding dependencies unless they clearly pay for themselves.

## License

[MIT](LICENSE)
