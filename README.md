# BackSync

A Windows 11 tray app that keeps folders in step and backed up, in plain language, for one person's laptop, home NAS
and external drives. It recognises a USB drive by what it is, not by its drive letter, catches up after time away, and
says so when a backup is getting old.

Status: prototype. The definition, design (with mockups and tutorials) and specification are written. The app is a
walking skeleton: the icon beside the clock, a window, and one backup by hand from `%USERPROFILE%\BackSync\Original`
to `%USERPROFILE%\BackSync\Backup`, which makes the backup equal to the original. What it replaces or removes there is
kept for 30 days. Both folders are made at the first start and get a small hidden marker
(`.backsync`), by which BackSync recognises them later. External drives are recognised by a marker and their serial numbers; this is
built and tested, but no screen lets a drive be chosen yet. The task and its results are kept in `%LOCALAPPDATA%\BackSync`.

| | |
|---|---|
| Stack | C#, .NET 10 (LTS), WPF; the sync engine is a class library with no Windows or UI references |
| Build | `dotnet build` (also compiles on macOS and Linux) |
| Test | `dotnet test` |
| Dependency | `Microsoft.Data.Sqlite` (MIT), the only one the app ships with; `packages.lock.json` pins what it brings along |
| Run | `dotnet run --project src/BackSync` (Windows only) |
| List the drives | `dotnet run --project tools/BackSync.Drives` (Windows only): what Windows reports about each drive, by which BackSync recognises it. It changes nothing |
| Documents | the `docs` branch, a worktree at `../BackSync.docs` |

Made with the VibeItOut plugin; see `CLAUDE.md`.
