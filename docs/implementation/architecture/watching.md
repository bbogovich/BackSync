# Arrivals and departures

Realizes the part of A-PLACE-1 that notices drives and network places, in `src/BackSync.Core`, and the notices, the lock
and the sign-in of A-WIN-1 in `src/BackSync.Windows`; implements R-PLC-003 and the window SCR-PLACE-01.

```mermaid
flowchart LR
  N[DeviceNotices] -->|partitions, network changed| W[PlaceWatcher]
  C[clock: every 30 s] --> W
  A[App: start, after sleep, after an answer] -->|Start, LookNow| W
  W -->|Look| D[DriveRegistry]
  W -->|Look| R[PlaceRegistry]
  W -->|Answers| P[NetworkProbe]
  R --> F[NetworkFolders] -->|probe first, 20 s limit| X[PlaceFolders]
  R -->|Changed| H[Home, window of the places]
  R -->|Changed| B[StoredBackup: stops its run]
  W -->|DrivesChanged| Q[DriveDialog]
```

| Symbol | What it does |
|---|---|
| `PlaceWatcher` | looks when Windows gives a notice, when asked, and every 30 seconds in case a notice was lost (C1 to C3) |
| `PlaceState` | present, away, locked, sign-in needed, blocked by Windows, unsure, or [released](unplugging.md) |
| `PlaceRegistry.Look`, `Last`, `Changed` | looks at one place now; its last known state without a look; tells that a state changed. The time it was last seen is stored while it is present and when it goes away (C11) |
| `NetworkProbe` | tries for 2 seconds to connect to port 445 of the computer, and sends nothing (C3) |
| `NetworkFolders` | stands in front of `PlaceFolders`: no answer, no access; an access runs on a thread of its own and counts as away after 20 seconds (C4) |
| `AccessErrors.StateOf` | which error of Windows means that the sign-in was refused, and which that Windows blocks the connection (C6) |
| `DeviceNotices` | turns `WM_DEVICECHANGE` and .NET's network events into the two notices |
| `NetworkSignIn.Ask` | opens the sign-in dialog of Windows for an address. BackSync never sees the password (C7) |
| `PlaceList`, `PlacesViewModel`, `PlacesWindow` | the cards of the drives and network places (SCR-PLACE-01) |

## When it looks

| Occasion | External drives | Network places |
|---|---|---|
| notice of Windows | at once, and again after 3 seconds, because the partition may not be ready yet (C10) | the same, when the network changed |
| every 30 seconds | only the list of letters is compared; the drives are asked when it differs, or while one is locked or cannot be read | the computer is probed; the folder is opened only when the place was not present |
| start, after sleep, after an answer about a drive | asked | probed, then opened |

A drive that was released to be unplugged is left out of every look until it arrives again ([Unplugging](unplugging.md)).

So neither an external drive nor the disks of a NAS are kept awake by the regular look (C9). The hourly look of Home
still opens the folders. The two columns are separate rounds: a NAS that hangs does not hold up a drive.

## The states

| State | How it is known |
|---|---|
| locked | reading the partition's name fails with the BitLocker error `0x80310000`. The drive is matched by its hardware serial number, the only one that can be read then; without one it is away. It keeps its letter when it is unlocked, so it is asked again every 30 seconds (C5) |
| sign-in needed | the access fails with an error for a wrong, missing or expired account or password, or with access denied |
| blocked by Windows | the access fails with 384 (SMB 1), 1272 (guest access) or `0x80090006` (signature) |
| unsure | the drive has an open question ([Drives](drives.md)) |

The two refusals are told apart for network paths only. Through a mapped letter without an address they are away.

## Losing a place during a run (C8)

`SyncEngine` looks whether both roots are there after the scan, before each removal and after each failure, and stops when
one is not. `StoredBackup` also stops the run when `PlaceRegistry.Changed` says that its original or the destination it is at left. The result is "stopped" and names
the place; what was copied stays recorded, and nothing is recorded as deleted.

## Decisions in the code

- **An access that hangs cannot be ended**, only left behind. While one hangs, no second one to that computer is started,
  so that threads do not pile up.
- **Notices only wake the watcher.** Windows' thread is never held up by a look.
- **A hidden window at the top level** receives the notices, because Windows does not send them to message-only windows
  and BackSync's own window may be closed.
