# BackSync — implementation

How the code on `main` realizes the specification: modules, data flow, build and run, configuration,
decisions taken in code and known debt. Pages cite the A- and R- items they realize.

- [Architecture](architecture/index.md): the projects and how they depend on each other
- [Engine](architecture/engine.md): scanning, planning, copying and setting files aside
- [Places](architecture/places.md): how a folder is recognised, and when it counts as away
- [Drives](architecture/drives.md): how an external drive is recognised, and when BackSync asks
- [Arrivals and departures](architecture/watching.md): how drives and the NAS are noticed, and the reasons why one cannot be used
- [Unplugging](architecture/unplugging.md): how a drive is released, from BackSync and from Windows
- [Checkpoints](architecture/checkpoints.md): how one is saved, and what is deleted when
- [Putting files back](architecture/restore.md): from a checkpoint, another computer's drive and "Recently removed", with undo
- [History](architecture/history.md): what is recorded, how long, and what is never deleted
- [Checking a drive](architecture/checking.md): what counts as damaged, going on later, giving way, and "Copy them again"
- [Show me first](architecture/preview.md): what a run would do, from its own plan, and what cannot be known before
- [Finding changes](architecture/changes.md): when a task has a reason to run again
- [Settings and a new computer](architecture/settings.md): files to leave out, the copy on each backup drive, loading it, and the report
- [Running by itself](architecture/running.md): which run comes next, the pause and the battery
- [Installing, updating and removing](architecture/installing.md): step by step from a clone, starting with Windows, and what is left alone
- [Store](architecture/store.md): what is remembered between runs, and how it survives a power cut
- [App](architecture/app.md): the window, the icon beside the clock, starting and stopping
- [Not built yet, and checks still open](open.md)

## Build and run

Needed: the .NET SDK 10 or later. The code is on the branch `main`; run these in its root.

- Build: `dotnet build`
- Test: `dotnet test`
- Run: `dotnet run --project src/BackSync` (Windows only; it does not install anything and does not start with Windows)
- Publish, with .NET inside: `dotnet publish src/BackSync -c Release -r win-x64 --self-contained -o artifacts/BackSync` (on macOS too)
- Install or update for this user: `.\artifacts\BackSync\BackSync.exe --install` (Windows only); [all steps](architecture/installing.md#step-by-step-on-the-windows-pc)
- List what Windows reports about each drive: `dotnet run --project tools/BackSync.Drives` (Windows only)
- Draw the icons again: `python3 tools/make-icons.py` (standard library only; it writes the committed files again)

Everything compiles on macOS too, and the tests run there; only the app and the drive list need Windows. The test
projects may run on a later runtime than .NET 10. Linux has not been tried. The app has never been run on Windows:
[what is still to be checked](open.md#not-yet-checked-on-windows).
Warnings are errors. `packages.lock.json` in each project names every package used, with its version.
