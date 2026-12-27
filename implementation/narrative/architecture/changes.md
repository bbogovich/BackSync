# Finding changes

Realizes the change hints of A-SCAN-1 (P2, K1) in `src/BackSync.Core` and the change notices of A-WIN-1.P3 in
`src/BackSync.Windows`; implements R-SCN-002.

**The app makes the finder but does not start it yet.** Nobody would answer when it asks for a run (R-RUN-002), and its
watches would hold drives for nothing. See [what is left to connect](#what-is-left-to-connect).

```mermaid
flowchart LR
  X[FolderNotices, Windows] -->|a path changed, or notices were lost| F[ChangeFinder]
  R[PlaceRegistry] -->|a place arrived or left| F
  T[clock] -->|15 min, 6 h| F
  A[App] -->|after sleep| F
  F -->|look at the path| S[FolderScanner.Find]
  F -.->|Due, not connected yet| Q[whoever runs the links]
  Q -.-> K[StoredTask]
  K -->|Begun, Ended| F
  E[SyncEngine] -->|Scanned: how long| F
```

| Symbol | What it does |
|---|---|
| `ChangeFinder` | knows for each link of an automatic task whether a run is needed, and tells it with `Due` |
| `ChangeFinder.Begun` | opens the watches before the run reads anything, so that nothing falls between scan and watch (C6) |
| `ChangeFinder.Ended` | what came of the run decides when the next one is due |
| `IFolderNotices`, `FolderNotices` | watch one folder with everything below it. The second uses .NET's `FileSystemWatcher` |
| `SyncEngine.Scanned` | how long the scan of both sides took, without the copying (C4) |
| `DriveJob.HearsOfRemovals` | whether Windows will tell BackSync before the drive is removed |

## From a notice to a run

1. A notice names a path. Left-out names and `.backsync` are dropped at once (`FolderScanner.IsLeftOut`).
2. The path is looked at until its size and time have been the same for 5 seconds (C2), at most once a second.
3. It is compared with the baseline. What is as both sides last agreed on was mostly written by BackSync itself, and
   is dropped (C8). A folder counts only when its name came or went, because Windows does not name what is in it.
4. When no path of the link is still changing, or 30 seconds after the first came to rest (C7), the link is due.

The run is an ordinary one. A notice decides nothing about what is copied or removed, and the questions about large changes and
two versions are asked as always.

## When a full scan is due

| Occasion | When |
|---|---|
| start, a new or changed task, the end of a pause, a place that arrives, after sleep | at once, when both places are there |
| notices were lost, or the watch ended | at once; after 1 to 15 minutes when the watch had lasted less than a minute (C9) |
| the last run was ended by an error | after 1 to 15 minutes |
| the last run could not start, or lost a place | when the place is there, after 10 seconds at the earliest |
| none of these | 15 minutes, ten times the last scan or 6 hours after the last start (C4, C5) |

`Due` is told once for a link until its run has begun, and again only after another interval.

## Drives

A watch keeps a folder open, so it holds a `DriveJob` like any other work. When the drive is asked for, `NoNewFile` closes
the watch on that thread, without taking a lock, before Windows is asked or answered ([Unplugging](unplugging.md)). Without Windows' word
the watch would block "Safely remove", so a drive for which that word cannot be had is not watched (C10).

## Decisions in the code

- **Telling the finder never waits.** Everything but `Begun` goes into a queue that a timer empties, because Windows gives
  the notices on its own threads and loses some when they are held up.
- **A lost watch is not repaired on the spot.** It is closed, a full scan is due, and the next watch opens when that begins.
- **The buffer is 64 KB**, the most that .NET allows for a folder on a network.

## What is left to connect

For R-RUN-002: subscribe to `Due` and run that one link (`StoredTask.Run` runs all links of its task), call `Start` once the places
are looked for, and call `Read` whenever a task is made, changed or paused. `Due` is an event for each link; a link that is told
twice before it has run needs one run. `Begun`, `Ended`, `Scanned`, `AfterSleep` and `Dispose` are connected.

## What is known of Windows, and what is not

Read on 26 December 2026:

- [.NET's documentation](https://learn.microsoft.com/en-us/dotnet/api/system.io.filesystemwatcher): when many changes come at once the
  buffer overflows and the changes are lost, with one notice about that; the buffer is memory that is never swapped out.
- [.NET 10's source](https://github.com/dotnet/runtime/blob/release/10.0/src/libraries/System.IO.FileSystem.Watcher/src/System/IO/FileSystemWatcher.Win32.cs):
  the watcher holds the folder open and shares it fully; `Dispose` closes it at once; after an error it stops, and after an overflow
  it goes on; one of the two names of a renaming can be missing. BackSync takes a missing name as lost notices.

`FolderNotices` is only compiled. Points 113 to 119 of [the open checks](../open.md#not-yet-checked-on-windows) say what has to be seen
on Windows.
