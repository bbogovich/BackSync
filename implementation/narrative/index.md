# BackSync — implementation

How the code on `main` realizes the specification: modules, data flow, build and run, configuration,
decisions taken in code and known debt. Pages cite the A- and R- items they realize.

- [Architecture](architecture/index.md): the projects and how they depend on each other
- [Engine](architecture/engine.md): scanning, planning, copying and setting files aside
- [Places](architecture/places.md): how a folder is recognised, and when it counts as away
- [Drives](architecture/drives.md): how an external drive is recognised, and when BackSync asks
- [Arrivals and departures](architecture/watching.md): how drives and the NAS are noticed, and the reasons why one cannot be used
- [Unplugging](architecture/unplugging.md): how a drive is released, from BackSync and from Windows
- [Finding changes](architecture/changes.md): when a task has a reason to run again
- [Running by itself](architecture/running.md): which run comes next, the pause and the battery
- [Store](architecture/store.md): what is remembered between runs, and how it survives a power cut
- [App](architecture/app.md): the window, the icon beside the clock, starting and stopping
- [Not built yet, and checks still open](open.md)

## Build and run

- Build: `dotnet build`
- Test: `dotnet test`
- Run: `dotnet run --project src/BackSync` (Windows only)
- Draw the icons again: `python3 tools/make-icons.py`

Everything compiles on macOS and Linux too, and the tests run there; only the app itself needs Windows.
Warnings are errors. `packages.lock.json` in each project names every package used, with its version.
