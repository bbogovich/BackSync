# Checkpoints

How a checkpoint is saved, repeated, listed and deleted (A-CHK-1, R-CHK-001, R-CHK-002, M-CHK-1, ADR-5). Getting files back is
[not built yet](../open.md#not-built-yet).

| Part | What it does |
|---|---|
| `SyncEngine.RunCheckpoint` | copies the whole folder into a new checkpoint |
| `CheckpointSchedule` | works out when the next one is due, and after how long a task counts as late |
| `Scheduler.Checkpoints.cs` | finds the checkpoints that are due and gives them their turn |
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
| It is due by itself, the battery is low, and a file is larger than 100 MB | nothing is written and no run is recorded; it waits for mains power |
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

"Start" in the setup saves the first one, and "Save one now" another at any time. "Only when I ask" is the choice that is set
beforehand, and tasks made before checkpoints could be repeated keep it. With "Every week", "Every month" or "Every 3 months" the
task is automatic and has `Repeat`; the page of the task changes it. A changed file starts nothing: `ChangeFinder` leaves
these tasks out, and so does "Update everything now", because each run is a full copy.

**When one is due** (R-CHK-002). `CheckpointSchedule.DueUtc` answers from the last runs in the store:

| Last runs | Due |
|---|---|
| none finished yet | now |
| one finished, also one that lacks files | one period after the date it bears, at the same local time. A shorter month counts to its last day: 31 January, 28 February, 28 March |
| that time is skipped when the clocks go forward | an hour later |
| several periods have passed | now, and once |
| the finished one bears a date more than a day ahead, because the clock was wrong | now |
| the last run failed: no room, or a folder that cannot be used | a day after it, at the earliest |
| the last run was cut off or stopped, also by the user or by the end of BackSync | an hour after it, at the earliest |

The two pauses are read from the store too, so a restart does not shorten them. BackSync cannot tell "Stop" from a run that was
cut off, so somebody who wants no checkpoint for now pauses the task.

**Who looks.** `Scheduler.FindCheckpoints` works this out at each look: at the start, at least once an hour, when a place comes
back, after a run, and when a task or the pause changes. It keeps no list of what is overdue. A checkpoint whose drive is away is
simply found again when the drive is back.

**Its place in the queue.** One that is due waits until the "same" and backup runs that involve its original have ended (C4). They do
not wait for it, unless both use the same drive or network computer.

**Low battery** (C6). A checkpoint without its large files would count as finished, and nothing would add them later. So one with a file of
more than 100 MB is put off as a whole, and starts when the power is back or the switch is turned off. One that has begun is finished.
One that the user starts never waits.

**Late.** A repeated checkpoint is late a week after it was due: 14, 38 or 99 days after the last one (R-HLT-001.C3). One that is saved
only on request is never late. A failure is told beside the clock once, and again only after a checkpoint was saved in between; the
card keeps saying it.

**Room.** Nothing is deleted to make room, and nothing warns before the drive is full: the setup shows what one checkpoint needs, and
a run that does not fit ends before it writes anything.

No scan of any task takes the folder `BackSync Checkpoints` along, nor the folder `.backsync` ([Listing](engine.md#listing-r-scn-001)).
