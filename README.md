# BackSync

A Windows 11 tray app that keeps folders in step and backed up, in plain language, for one person's laptop, home NAS
and external drives. It recognises a USB drive by what it is, not by its drive letter, catches up after time away, and
says so when a backup is getting old.

Status: prototype. The definition, design (with mockups and tutorials) and specification are written; the app is not
built yet.

| | |
|---|---|
| Stack | C#, .NET 10 (LTS), WPF; the sync engine is a class library with no Windows or UI references |
| Build | `dotnet build` (also compiles on macOS and Linux) |
| Test | `dotnet test` |
| Run | `dotnet run --project src/BackSync` (Windows only) |
| Documents | the `docs` branch, a worktree at `../BackSync.docs` |

Made with the VibeItOut plugin; see `CLAUDE.md`.
