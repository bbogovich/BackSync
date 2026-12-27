# BackSync

A Windows 11 tray app that keeps folders in step and backed up, in plain language, for one person's laptop, home NAS
and external drives. It recognises a USB drive by what it is, not by its drive letter, catches up after time away, and
says so when a backup is getting old.

## Status

A prototype. **BackSync has never been run on Windows.** It was written on a Mac, where it compiles and its automated tests
pass. The windows, the icon, installing, and everything that asks Windows about drives or the network have only been
compiled. What has to be checked on Windows is listed in `implementation/narrative/open.md` on the branch `docs`. Try it first with
throwaway folders, not with files you need, and do not let it be your only backup.

What is built:

- **Three kinds of task**, set up step by step: a backup to one or more places, two folders kept the same in both directions, and
  checkpoints, which are full copies that stay as they are. A place is a folder on the computer, on an external drive or on a NAS.
- **Runs by themselves** when files change or a drive or the NAS comes back, or only on request. Checkpoints can be repeated every week,
  month or 3 months. Everything, or one task, can be paused.
- **Questions first**: before an unusually large change, when a first run would replace or remove files, and when a file was changed on
  both sides. "Show me first" lists what a run would do.
- **Getting files back** from a checkpoint or from the replaced and removed files, which are kept for 30 days unless you change that.
- **Keeping an eye on it**: a status and a reminder when a backup is late, a history of 90 days, a check of the files on a drive, and
  "Unplug" for external drives.
- **Settings**: names to leave out, and a copy of the settings on each backup drive, to load on a new computer.

What is missing, or can surprise you (the whole list is in `open.md` too):

- A drive cannot be taken out of a task, and BackSync cannot be told to forget a drive.
- The program is not signed, so Windows may warn about it or block it. It does not look for new versions.
- Only external drives get a copy of the settings. If you back up to a NAS alone, there is none.
- Two computers must not back up into the same folder. BackSync does not notice it, and each would remove what only the other has.
- Files that are deleted slowly, over many hours, are not asked about. They are still kept for the days you set.
- Nothing warns before checkpoints fill a drive, and none is deleted by itself.
- If the hidden folder `.backsync` is deleted from a folder of a task, that folder counts as away, and BackSync
  has no way yet to give it back to the task.

| | |
|---|---|
| Install | On the Windows PC, from a clone, with the .NET SDK 10 or later: the steps are in `implementation/narrative/architecture/installing.md` on the branch `docs`. There is no download. Updating and removing are there too |
| Stack | C#, .NET 10 (LTS), WPF; the sync engine is a class library with no Windows or UI references |
| Build | `dotnet build` (also compiles on macOS; Linux has not been tried) |
| Test | `dotnet test` |
| Dependency | `Microsoft.Data.Sqlite` (MIT), the only one the app ships with; `packages.lock.json` pins what it brings along |
| Run | `dotnet run --project src/BackSync` (Windows only), without installing. It uses the same settings, history and tasks as an installed BackSync. If one is running already, only its window opens: stop it first |
| List the drives | `dotnet run --project tools/BackSync.Drives` (Windows only): what Windows reports about each drive, by which BackSync recognises it. It changes nothing |
| Documents | the `docs` branch, a worktree at `../BackSync.docs`: definition, design with mockups and tutorials, specification, and how the code is built |

Made with the VibeItOut plugin; see `CLAUDE.md`.
