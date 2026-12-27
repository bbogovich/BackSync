# Places

Realizes A-PLACE-1 in `src/BackSync.Core`, with one part of A-WIN-1 in `src/BackSync.Windows`; implements R-PLC-001,
R-PLC-002.C17 and R-SAF-003. External drives have [a page of their own](drives.md), and so has
[how it is noticed that a place comes or goes](watching.md).

```mermaid
flowchart LR
  T[StoredTask] -->|Choose, Resolve| R[PlaceRegistry]
  T -->|Check| P[FolderPairs]
  P -->|Spot, IsIn| R
  P -->|tasks, places| S
  R -->|Look| F[PlaceFolders]
  R -->|CanWrite, WriteMarker| M[FileMover]
  R -->|NetworkAddress, IsNetwork| L[DriveLetters]
  R -->|Look, SetUp, Find| D[DriveRegistry]
  R -->|IStore| S[(Store)]
```

| Symbol | What it does |
|---|---|
| `PlaceRegistry.Choose` | makes a folder a place, or finds the place it already is. It refuses a folder that cannot be opened, that must be written to and cannot be (C5), or that is a copy of a place still present (C7) |
| `PlaceRegistry.Resolve` | the path of a place for the run that starts now, or null when it is away (C4, C6). Nothing else hands a path to the engine (A-PLACE-1.K1) |
| `FolderPairs.Check` | says why a new task, or one more destination of a stored one, cannot work with its folders, or null (R-SAF-003). It writes nothing |
| `PlaceFolders.Look` | whether a folder can be read, whether it is empty, and the placeId in its marker |
| `PlaceMarker` | the name and the contents of `.backsync/place.json` |
| `FileMover.CanWrite`, `WriteMarker` | the writing, because only the file mover writes to the user's folders (A-COPY-1.K1) |
| `DriveLetters` | asks Windows for the network address behind a letter with `WNetGetConnection` (C3) |

## What makes a place present

| Place | Present when |
|---|---|
| with a marker | the folder can be read and the marker holds this place's id |
| on an external drive | the drive is recognised, and the row below or above holds for the folder on it |
| without one (an original that cannot be written to) | the folder can be read and is not empty |

`StoredTask` resolves the original and each destination before a run. If one of the two is away that run does not start, none is recorded, and Home shows
"Away" with the name of the folder (V1), or the reason when the drive is locked or the NAS refuses.

## Folders that cannot work together (R-SAF-003)

`FolderPairs.Check` returns a `FolderRefusal`: the reason, which of the two folders it is about, and the name of the other
task or a folder to take instead. The first that applies is returned:

| Reason (`PlaceRefusal`) | When |
|---|---|
| `CannotOpen`, `DriveUnsure` | the folder cannot be judged |
| `AlreadyUsed`, `Overlaps` | it is the original or another destination of the task, or one is inside the other (C1) |
| `WholeDrive` | it is all of a drive or share; `Suggestion` is a folder on it (C5) |
| `UsedByTask` | it meets a folder that another task writes to, and one of the two tasks is a backup (C2, C6) |
| `Circle` | a change could come back through other tasks (C3, C7) |

**How two folders are compared**, in this order:

1. The marker: the same id is the same place.
2. The drive with the path below its root, or the address with the path, without upper and lower case and in one
   Unicode form. A letter is replaced by its network address when Windows names one.
3. The markers of the folders above the chosen one, and the markers of known places looked for below it.

**What cannot be told apart**

- Two folders without markers under addresses that Windows does not connect: a NAS by name and by IP address, or
  through a letter without an address. An original that cannot be written to never gets a marker.
- Links, and shares inside other shares, unless a marker shows it.
- Two known places that lie in each other under different addresses: only their stored addresses are compared.
- `..` in a path is not resolved, so the caller passes a full path.
- A copy, made by the user, of a folder that has a marked folder in it is refused as if it were the original one.

## Setting up a task (`TaskSetup`)

[The setup dialog](app.md#setting-up-a-task-r-ui-001) asks `TaskSetup` for all it shows:

| Call | What it does |
|---|---|
| `Offers` | the NAS of which a folder is in use, and the connected drives, by name |
| `NewDriveOf` | the drive of a folder when the user has to name it first |
| `CheckOriginal`, `Check` | why a folder, or a pair, cannot be used. They open folders, so they are not called on the thread of the window |
| `Measure`, `Compare` | the sizes, and the comparison when both folders contain files |
| `Start` | makes the places and stores the task |

`Start` lets no drive be unplugged meanwhile and goes in this order: check all pairs; mark the original; check all again, because the marker
may now show that two folders are one; make new folders and mark the destinations; store the task. When a step is refused or
fails, `PlaceRegistry.TakeBack` removes the markers and places that this start made, in reverse, and a folder that it made is
deleted if it is empty. What was there before stays as it was (R-UI-001.C6).

For one more destination of a stored backup, [the page of the task](app.md#the-page-of-a-task-scr-task-01) calls `TaskSetup.Add`:
it checks the folder, makes it when it is new, and calls `StoredTask.AddDestination`, which checks again before it writes
anything (C8). A folder that was made for nothing is removed if it is empty. Two such calls at the same moment are not checked
against each other, except for the same folder.

## Decisions in the code

- **The folder is opened before its address is asked for**, because that connects a letter Windows only remembers.
- **Whether a folder can be written to is tried**, with a file that deletes itself. Permissions as listed do not tell
  the truth on many network drives.
- **A damaged marker counts as a missing one; a marker that cannot be read just now makes the place away** (C8).
  Otherwise a short fault of the network would give a known folder a new identity.
- **A place whose marker was deleted is not marked again by itself.** It stays away until the folder is chosen again.
- **A place without a marker is known by its path**, and keeps its id when it can be marked later.
- **A place on an external drive is stored with the drive and the path below its root,** never with the letter.
- **A place stored with a letter** by an earlier version is given its drive at the first look at which an external drive is
  connected: every external drive is searched for the place's own marker at the same path. With exactly one, the drive is
  set up if it is not known yet, and the place is stored with it. With none or two the place is away and stays as it was.
  When the letter is that of a disk in the computer, nothing is searched. A place without a marker is away until it is
  chosen again (R-PLC-002.C17).
- **If the folder cannot be hidden, the marker is written all the same.**
