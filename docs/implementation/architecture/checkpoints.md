# Checkpoints

How a checkpoint is saved, listed and deleted (A-CHK-1, R-CHK-001, M-CHK-1, ADR-5). Repeating them and getting files back are
[not built yet](../open.md#not-built-yet).

| Part | What it does |
|---|---|
| `SyncEngine.RunCheckpoint` | copies the whole folder into a new checkpoint |
| `CheckpointStore` (`ICheckpoints`) | makes, lists, reads and deletes the checkpoints of a place |
| `StoredTask.Checkpoints`, `DeleteCheckpoint`, `RemoveUnfinished` | the same for a task, in its turn and with the drive marked as in use |
| `TaskViewModel.Checkpoints.cs` | the table and the question on the page of a task (SCR-TASK-01.E6, I2) |

## On the drive

```
BackSync Checkpoints/
  Family photos/
    2026-12-01 2015/          the files, read-only
    2026-12-01 2015.jsonl     the list
```

The first line of the list says whose checkpoint it is and whether it is finished. Each further line is a file, with size, time
and SHA-256, or a path that was skipped, with the reason. The list is there before the first file, with the paths to come, and is
only replaced as a whole. After a task is renamed, new checkpoints go into a folder of the new name; all are found by the task's id.

## A run

1. What is left of unfinished checkpoints of this task is removed.
2. The folder is scanned. When it does not fit, the run ends before anything is written (C9).
3. The list is written, then every file is copied, checked and marked read-only. A drive that keeps no such marks goes without.
4. The list is replaced by the final one, which says "finished" (C5).

| What happens | Result |
|---|---|
| A file is in use, changes while it is copied, cannot be read, is too large for the drive or has a name that Windows does not allow | it is skipped and listed; the checkpoint is finished, but the run is no success, and the status says "without 2 items" |
| Stopped, drive unplugged or released, power cut | unfinished: never listed, removed later |
| The drive becomes full, or no file can be copied | the new checkpoint is removed at once, as far as the drive allows |

A file that changed before its turn is copied as it is then. Files in use are not tried again after 1, 5 and 15 minutes, because
that would be another full copy.

## What is deleted, and when

- **A finished checkpoint** only after the question on the page of the task. Nothing is deleted by number, by age or for room.
- **An unfinished one** at the next run, when a place comes or goes, a minute after the start and every hour. Its list must name this task.
- **Only the files that the list names** are deleted, then the folders that are empty, and the list last. Other files in the folder stay.
  A path that leads out of the folder, or through a link, is not followed.
- **Never:** a folder without a list, or with one that cannot be read, and the checkpoints of other tasks and computers.
- Deleting first marks the list as unfinished. A deletion that is cut off is therefore finished later, and never leaves a
  checkpoint that looks complete.
- What is unfinished when its task is removed stays on the drive (R-RUN-002.C12).

## When they run

A checkpoint task runs only on request: "Start" in the setup saves the first one, "Save one now" another. A change in the folder
starts nothing: `ChangeFinder` leaves these tasks out. "Update everything now" leaves them out as well, because each run is a full
copy. They have no reminder time and are never late (R-HLT-001.C3). A run counts as started by the user, so a low battery does not
put large files off (R-RUN-001.C6).

No scan of any task takes the folder `BackSync Checkpoints` along, nor the folder `.backsync` ([Listing](engine.md#listing-r-scn-001)).
