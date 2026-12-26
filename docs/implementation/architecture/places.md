# Places

Realizes A-PLACE-1 in `src/BackSync.Core`, with one part of A-WIN-1 in `src/BackSync.Windows`; implements R-PLC-001.

```mermaid
flowchart LR
  T[StoredBackup] -->|Choose, Resolve| R[PlaceRegistry]
  R -->|Look| F[PlaceFolders]
  R -->|CanWrite, WriteMarker| M[FileMover]
  R -->|NetworkAddress, IsNetwork| L[DriveLetters]
  R -->|IStore| S[(Store)]
```

| Symbol | What it does |
|---|---|
| `PlaceRegistry.Choose` | makes a folder a place, or finds the place it already is. It refuses a folder that cannot be opened, that must be written to and cannot be (C5), or that is a copy of a place still present (C7) |
| `PlaceRegistry.Resolve` | the path of a place for the run that starts now, or null when it is away (C4, C6). Nothing else hands a path to the engine (A-PLACE-1.K1) |
| `PlaceFolders.Look` | whether a folder can be read, whether it is empty, and the placeId in its marker |
| `PlaceMarker` | the name and the contents of `.backsync/place.json` |
| `FileMover.CanWrite`, `WriteMarker` | the writing, because only the file mover writes to the user's folders (A-COPY-1.K1) |
| `DriveLetters` | asks Windows for the network address behind a letter with `WNetGetConnection` (C3) |

## What makes a place present

| Place | Present when |
|---|---|
| with a marker | the folder can be read and the marker holds this place's id |
| without one (an original that cannot be written to) | the folder can be read and is not empty |

`StoredBackup` resolves both places before each run. If one is away no run starts, none is recorded, and Home shows
"Away" with the name of the folder (V1).

## Decisions in the code

- **The folder is opened before its address is asked for**, because that connects a letter Windows only remembers.
- **Whether a folder can be written to is tried**, with a file that deletes itself. Permissions as listed do not tell
  the truth on many network drives.
- **A damaged marker counts as a missing one; a marker that cannot be read just now makes the place away** (C8).
  Otherwise a short fault of the network would give a known folder a new identity.
- **A place whose marker was deleted is not marked again by itself.** It stays away until the folder is chosen again.
- **A place without a marker is known by its path**, and keeps its id when it can be marked later.
- **An external drive counts as part of the computer, with its letter,** until drives are recognised (R-PLC-002).
- **If the folder cannot be hidden, the marker is written all the same.**
