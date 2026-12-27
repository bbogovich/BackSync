# Store

Realizes A-STORE-1 in `src/BackSync.Store`, behind the interface `IStore` of `src/BackSync.Core`; implements
R-DAT-001.C1, C2, C3 and C8.

```mermaid
flowchart LR
  App -->|Open| S[SqliteStore]
  S -->|StoreOpening: ready, started again, too new, unavailable| App
  B[StoredTask] -->|IStore| S
  S --> D[(backsync.db)]
  App --> L[LogFile] --> F[logs/backsync.log]
```

| Symbol | What it does |
|---|---|
| `IStore` | places, drives, tasks with their links, baselines, questions about files, runs and settings (M-PLC-1, M-DRV-1, M-TSK-1, M-LNK-1, M-FIL-1, M-QUE-1, M-RUN-1, M-SET-1); `IHistoryStore` is the [history](history.md), `ICheckStore` the [checks](checking.md). When a method returns, what it wrote is on the disk |
| `SqliteStore.Open` | opens or makes the database and says what it found; it never throws for a bad file or a full disk |
| `Layout.Steps` | the versions of the layout, one script for each step |
| `LogFile` | what was going on at each problem, and of the error its kind, its numbers, and the classes and methods it came through. It leaves out the text of the error, because that can name files, folders and people (R-UI-002.C7). At 1 MB the file becomes `backsync.log.old`, replacing the one before |

Everything is in `%LOCALAPPDATA%\BackSync` (C1).

## Surviving a power cut (C2)

Each change is one transaction in a write-ahead log, and `synchronous = FULL` makes SQLite write it through to the disk
before it returns. A test ends a writing process at 200 random moments and finds every entry it had reported. That
cannot show what reached the disk, so another test checks the setting itself.

The baseline of a file is written after each copy, in a transaction of its own (R-CPY-001.C3). The two-way sync plans from it and writes it after each step; a backup writes it, and reads it only to know what a [large change](engine.md#large-changes-r-saf-002) is. `SaveTask` deletes the baseline of a link whose destination, or whose original folder, becomes another place (R-SYN-002.C9).

A question about a file (M-QUE-1) has its link and its path as the key, regardless of case. Saving a new one replaces the old with its
answer, and an answer names the id of the question, so it cannot reach a newer one. Questions go with their link.

`RemoveTask` forgets a task with its links and all that belongs to them. It changes nothing on a drive.

A run is recorded as stopped when it starts and gets its result when it ends, so one that is cut off reads as stopped
(M-RUN-1.I1).

## Damage (C3)

Opening runs SQLite's `quick_check`. When the file is not a database or its pages are wrong, it is renamed to
`backsync-damaged-<date>-<time>.db`, with its log, and an empty one is made. Every other error (a full disk, no
permission, the file in use for more than 3 seconds) leaves the file alone and is reported as unavailable, because an
empty store would throw away a good one. An empty file counts as new, not as damaged.

With 300,000 baseline entries (57 MB) opening took 56 ms on the Mac the code was written on.

## Versions of the layout (C8)

The version is SQLite's `user_version`. The steps an older database lacks run in one transaction, so a step that fails
leaves the older version. A newer version is recognised before anything is written, and refused. A released step is
never changed; the next version is a new step at the end of the list.

| Version | Adds |
|---|---|
| 1 | places, tasks, links, baselines and runs |
| 2 | whether a place has a marker (M-PLC-1.F6). Places from version 1 have none; each task marks its folders with its next run |
| 3 | when a link was made and when the user was last told that it is late (M-LNK-1.F6, F7), and how many items a run skipped (M-RUN-1.F8). An older link counts from its first run, or from the upgrade when it had none; the number of an older run stays unknown |
| 4 | the known drives, what was left alone (M-DRV-1), and the drive of a place. Places of an older version have none; they are given one as [Places](places.md#decisions-in-the-code) says |
| 5 | nothing; the key of each path in a baseline is written again, now also in Unicode form C (R-CPY-003.C4). Of two entries that become one, one stays |
| 6 | what runs have removed or replaced lately, and which files wait for the answer to a [large change](engine.md#large-changes-r-saf-002) (`recent_change`, `waiting_change`; M-LNK-1.F8, F9). A database of an older version starts with neither |
| 7 | the [questions about files](engine.md#files-in-question-r-saf-001) and their answers (`question`; M-QUE-1) |
| 8 | what holds for all tasks (`setting`, always one row; M-SET-1): since when everything is paused, whether the user was reminded of it, and whether large copies wait while the battery is low, which an older database starts with |
| 9 | nothing; the index of the runs is made again, so that the last run of a link is the one added last, whatever the clock said (R-CHK-002.C5) |
| 10 | the [history](history.md): entries, their files, what was left, and which drives are away (`history`, `history_item`, `history_left`, `history_away`; M-HIS-1, M-RIT-1). It starts empty; runs of older versions are not carried over, because their files are not known |
| 11 | how far the [check of each drive](checking.md) is and what it found (`drive_check`, `drive_damage`; M-DCK-1, M-DMG-1). Both start empty |
| 12 | the [settings](settings.md) for all tasks: days for new tasks, names to leave out (none), the switch for temporary files (on), and the identity of this computer, which it gets when it is first needed (M-SET-1) |

## Decisions in the code

- **The key of a path** is the path in Unicode form C and upper case (`PathNames.Key`), because SQLite's own comparison without case knows only A to Z.
- **Enumerations are stored by name**, so renaming one in the code needs a step.
- **One connection and one lock** serve all threads.
- **The last success of a link** is set only by a complete run without skipped files (M-LNK-1).
