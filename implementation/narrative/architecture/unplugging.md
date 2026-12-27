# Unplugging a drive

Realizes the part of A-RUN-1 that ends the work on a drive, in `src/BackSync.Core`, and the release of A-WIN-1.P2 in
`src/BackSync.Windows`; implements R-PLC-004, "Unplug" in SCR-PLACE-01 and the entries of the menu in SCR-HOME-02.

```mermaid
sequenceDiagram
  participant U as window or menu
  participant W as DriveWork
  participant J as run (DriveJob)
  participant D as DriveRegistry
  participant X as DriveRemoval (Windows)
  U->>W: Unplug
  W->>J: NoNewFile, and Now after 10 s
  J-->>W: ended, files closed
  W->>D: LetGo, waits for a look that is going on
  D->>X: Eject
  X-->>U: confirmed, or in use
```

| Symbol | What it does |
|---|---|
| `DriveWork.Begin` | every piece of work with files on a drive holds a `DriveJob`: the setup of the folders, a run, deleting set-aside files, [watching a folder](changes.md#drives). It returns none while a drive of the work is being released or was released (C1, C5) |
| `DriveJob.NoNewFile`, `Now` | finish the current file and stop; give the current file up as well |
| `DriveWork.Unplug` | the steps above. It answers released, in use, in use by BackSync itself or not connected, and can take more than 20 seconds |
| `DriveRegistry.LetGo`, `Hold`, `UseAgain` | which drives are left alone, and until when |
| `IDriveRemoval`, `DriveRemoval` | asks Windows to eject, and hears its announcement of a removal |
| `PlaceState.Released` | "Can be unplugged", until the drive arrives again |
| `PlacesViewModel.UnplugAsync` | the state on the card, the text that says whether another program or BackSync itself still uses the drive (SCR-PLACE-01.S10, S11), and the events for the notification (`Released`) and for the window (`Refused`) |

## From BackSync

1. No new work starts on any partition of the device, and a run on it starts no new file (C1, C7).
2. After 10 seconds the current file is given up. A run has 10 more to delete its unfinished copy. If it still goes on,
   Windows is not asked and the drive counts as in use (C10), as `InUseByBackSync`; the text then says that BackSync itself
   has not let go yet.
3. `LetGo` asks Windows under the lock that every look at a drive takes, so that no look has a handle open (C2, C9).
4. Only a confirmation counts as released (C3). Anything else, an error too, makes the drive usable again (C8). The
   numbers of the result and of the reason go to the log, but not the name that Windows gives for whoever refuses.

A run that was stopped ends like one that lost its folder: what was copied stays recorded, and nothing as deleted.

## From Windows

"Safely remove" asks every program that has registered a handle on the drive. BackSync has one **only while work goes on**
or a folder of an automatic task is [watched](changes.md#drives) there;
otherwise it has nothing open there, and nothing to close. When it is asked, it gives the current file up at once, waits
at most 5 seconds for the work and for a look, closes the handle and agrees (C4, C6). Windows says itself when the drive can
be unplugged, so BackSync shows no notification.

If another program refuses, Windows tells that the removal is cancelled, and the drive is used again. That news may be lost,
so a drive that is still there after 30 seconds is used again too (C8).

## Until it arrives again (C5)

A released drive may still be listed with its letter. The regular look and the one after a notice therefore leave it out.
It counts as arrived when the letter was gone in between, or when Windows gives another device behind the letter
(`IPartitions.GetMounted` names both).

## Decisions in the code

- **The whole device goes.** Windows is asked for the parent of the disk, when that is marked as removable, and
  otherwise for the disk. All its partitions are released together.
- **No second try.** After a refusal the user closes the other program and clicks again.
- **The answer to Windows is given on the window's thread**, because the message waits for it. The window can stand still
  for up to 5 seconds.
- **A refusal is not a notification**: the user has just asked, so the window "Drives and places" opens (UXR-GEN-004.C1).

## What is known of Windows, and what is not

From Microsoft Learn, read on 26 December 2026:
[`CM_Request_Device_EjectW`](https://learn.microsoft.com/en-us/windows/win32/api/cfgmgr32/nf-cfgmgr32-cm_request_device_ejectw)
prepares a removable device for safe removal and gives a reason when it is refused; after
[`DBT_DEVICEQUERYREMOVE`](https://learn.microsoft.com/en-us/windows/win32/devio/dbt-devicequeryremove) all handles
to the device must be closed, or the removal fails.

Nothing of `DriveRemoval` has run yet. Points 54 to 61 of [the open checks](../open.md#not-yet-checked-on-windows) say what has to
be seen on Windows.
