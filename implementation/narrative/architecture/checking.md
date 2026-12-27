# Checking a drive

Every file of the backups and checkpoints on a drive or NAS is read and compared with the SHA-256 it was copied with
(A-HLT-1, M-DCK-1, M-DMG-1, R-HLT-003, SCR-PLACE-01.E4, SCR-HIST-01.E4). Nothing here was tried on Windows yet: [points 180 to 191](../open.md).

| Part | What it does |
|---|---|
| `DriveChecker` | what there is to check, and the reminder |
| `DriveChecker.Session` | one check: order, turns, position, verdict on each file |
| `DriveChecker.Repair` | "Copy them again" |
| `ICheckStore`, `SqliteStore.Checks` | how far each check is, the damaged copies, and the SHA-256 found by comparing |
| `DriveChecksViewModel`, `DriveCheckViewModel` | one object for each drive as long as the app runs, so a check goes on when the window is closed |
| `PlacesWindow`, `HistoryView`, `LeftList` | the button and the result on the card; the damaged files and "Copy them again" in the history |

Only one-way backups and checkpoints are read. In a two-way sync either side may be the newer one, so there is no copy to be compared with.
Checkpoints are found through the tasks that use the drive: those of a task that was removed are read only if another checkpoint task saves in the same folder.

## What counts as damaged (C3, C9, C10)

| Of a backup | Verdict |
|---|---|
| size and time as the last run left them, other SHA-256 | damaged: its contents are not what was copied |
| not there, though its folder is | damaged: missing; not compared when the name is [left out](settings.md#when-the-list-changes-c11) now |
| the drive reports an error at two attempts, and is still there | damaged: cannot be read |
| the folder of the backup is not on the drive | one row for the whole folder |
| no stored SHA-256, and the original, unchanged since, differs | damaged, but it is not known which of the two is right |
| size or time differ from what the last run left: changed on the drive, or being replaced | not compared |
| open in another program, changed while it is read, a link, or stored online only | not compared |
| no stored SHA-256, and no unchanged original | not compared |
| the original has changed and was not copied yet | compared with the stored SHA-256 as always |
| a file that BackSync did not put there | ignored |
| the drive or the NAS is gone | the check ends there, and nothing is named |

Nobody changes a checkpoint, so there every difference in size or contents is damage, whatever its date says; a file that is in use is
not compared. If its list cannot be read, that is the finding.

When both sides of a file without a SHA-256 were read, are equal and did not change meanwhile, the SHA-256 is stored (C8). The store
refuses it if the baseline has been written by a run since.

!!! warning "What a check does not prove"
    Files are read through the cache of Windows. For a file that was copied or read shortly before, Windows can answer from memory, and
    then the check says nothing about the drive. The page says so. Reading past the cache needs `FILE_FLAG_NO_BUFFERING`, with
    buffers, positions and lengths that fit the sectors; it has no read-ahead, and works differently on network folders.

## Stopping and going on (C4, C11)

Backups and checkpoints are read in the order of their dates, and files in the order of their names. The position is the last file that was read.

- It is written with everything found up to there in one transaction, at most every 5 seconds, and at the end. After a power cut the files of
  the last seconds are read again.
- "Go on" starts after that position with the present list. A file that was removed is not missed; one that was added before the position is left
  to the next check.
- So "the last complete check" has a start and an end. If they are more than a day apart, both are shown. The reminder counts from the
  start, because that is how old the first files read are.
- A new check deletes the findings of the one before when it begins, but its date stays until the new one is complete.

## Giving way (C7, C13)

`Scheduler.AskToRead` gives a check a turn like a run, and `Turn.GiveWay` is set when a run or a restore waits for the drive.

1. The check finishes the present file, or gives it up after 10 seconds.
2. It returns the turn and asks for a new one, behind those that wait.
3. Each turn reads at least one file, and a file given up once is read to its end the next time. So a check always advances. A run
   can then have to wait for one large file.

"Unplug" ends the check after the present file, and at once when Windows wants the drive back. The check does not go on by itself afterwards. "Stop" ends it at once.
"Pause everything" and a low battery do not hold it, because the user started it. The computer is kept awake only while it has a turn, and only on mains power (R-RUN-001).

## "Copy them again" (C5, C12)

It goes through the damaged files of backups, and for each:

1. The copy is looked at again. If it is right by now, the finding is deleted and nothing is written.
2. The original must have the size and time of the last run, and its contents the stored SHA-256.
3. The original is copied under a temporary name and compared.
4. The damaged file is set aside for at least 30 days, and the new copy gets the name.

| It is left, with the reason | |
|---|---|
| the original is gone, or stored online only | nothing to copy from |
| the original has another size or time, or the copy is no longer the damaged one | the next run deals with it |
| the original has the size and time but other contents | it may be damaged itself |
| no SHA-256 is stored | it is not known which of the two is right |

## The reminder (C6)

`TakeReminders` is asked with the hourly look. It names a drive 6 months after the start of its last complete check, or after its first backup or checkpoint task
was made. It is stored that it was named, so it is not named again before it has been checked. A drive that is away is named too; the
text says to connect it. While a check runs nobody is reminded.

## Size and time

50,000 files of 10 bytes, on the Mac the code was written on, with the file system of the tests:

| | |
|---|---|
| reading and hashing the files alone | 1.17 s |
| the whole check | 1.54 s |
| 100 times writing the position | 5 ms |

With files of a usual size the time is that of the drive: 2 TB at 150 MB/s take almost four hours.
