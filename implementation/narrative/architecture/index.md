# Architecture

| Project | Target | Realizes | Holds |
|---|---|---|---|
| `src/BackSync.Core` | `net10.0` | A-CORE-1, A-SCAN-1, A-COPY-1, A-PLACE-1, A-RUN-1, A-HLT-1 (the status) | [the engine](engine.md): scan, plan, copy; [the places](places.md), [the drives](drives.md), [their coming and going](watching.md) and [their release](unplugging.md); [finding changes](changes.md) and [running by itself](running.md); [installing and starting with Windows](installing.md); the status; what is remembered, and the interface `IStore` |
| `src/BackSync.Store` | `net10.0` | A-STORE-1 | [the store](store.md): the database, its layouts and the log |
| `src/BackSync.Presentation` | `net10.0` | A-UI-1 | [the state and the texts](app.md) of the interface, without any reference to it |
| `src/BackSync.Windows` | `net10.0-windows` | A-WIN-1 | calls to Windows; so far the single running instance and the signal that ends it, [the start entry, the list of installed apps and the Start menu](installing.md), the address behind a drive letter, which items of a folder are links, the free room of a drive, the connected external partitions with their serial numbers and whether they are locked, the notices about devices and the network, the notices about changes in a folder, the release of a drive, the sign-in dialog, the source of power, and the request to stay awake |
| `src/BackSync` | `net10.0-windows10.0.19041.0`, WPF | A-UI-1 | [the windows, the dialogs and the icon](app.md) |
| `tools/BackSync.Drives` | `net10.0-windows` | | a console program that lists what Windows reports about each drive; it uses `BackSync.Windows` and is not shipped |
| `tests/BackSync.Core.Tests` | `net10.0` | | the engine, the places and the drives, on places in memory and on temporary folders |
| `tests/BackSync.Store.Tests` | `net10.0` | | the store, on real files; it ends `tests/BackSync.Store.Writer` by force 200 times |
| `tests/BackSync.Presentation.Tests` | `net10.0` | | the states of the window, the notifications, the words used, and the XAML files read as text |

```mermaid
flowchart LR
  App[BackSync] --> Presentation[BackSync.Presentation]
  App --> Windows[BackSync.Windows]
  App --> Store[BackSync.Store]
  App --> Core[BackSync.Core]
  Store --> Core
  Presentation --> Core
  Windows --> Core
```

Of A-CHK-1 the core has the [checkpoints](checkpoints.md); and [puts files back](restore.md). A-HLT-1 has its status in the [engine](engine.md#status-and-lateness-r-hlt-001), the [history](history.md) and the [check of a drive](checking.md).

The specification puts the interface in one element, A-UI-1. In the code it is two projects, so that everything except
the drawing of the window is tested without Windows.

`src/BackSync` names a version of Windows in its target to read the text size that the user has set (`UISettings`). This adds
about 25 MB of Microsoft's own libraries to the output, and no package.
