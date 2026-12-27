# History

What happened, and what happened to a file, for 90 days (A-HLT-1, M-HIS-1, M-RIT-1, R-HLT-002, SCR-HIST-01).
Nothing here was tried on Windows yet: [points 170 to 179](../open.md).

| Part | What it does |
|---|---|
| `HistoryLog`, `HistoryRun` | write the history: an entry at once, or one that is begun, gets its files and is ended |
| `IHistoryStore`, `SqliteStore.History` | the tables, the search and the deletion |
| `StoredTask.History` | the entries of a task, with the names of that moment |
| `HistoryViewModel`, `HistoryTexts` | the page and its sentences |
| `HistoryView` | the page in the window, opened with "History" on Home |

## What is recorded

| Recorded | Not recorded |
|---|---|
| each run with its result and numbers, and each file copied, replaced or removed | the files of a checkpoint; its own list has them |
| each file skipped, with the reason, and each file that waits for an answer | folders, and files of which only the time was corrected |
| answers: about a file, a large change, the first match, a drive | old versions that are opened to look at them |
| files put back after a large change, restores and their undo, file by file | folders of this computer that are gone |
| drives and computers on the network that leave and come back | the same while BackSync is not running |

## The same step as the baseline (C7)

`HistoryRun.Write` hands the note of a file to the store together with the baseline ([M-FIL-1](../../specification/architecture/model.md)), and both are one
transaction. The entry gets its numbers when it ends. When BackSync ends before that, the entry has no end; the store then counts its
notes and lists it as stopped.

- **A failure never ends a run (C8).** The baseline is then written without the note, and the log file gets the error. An entry whose number of files
  is higher than its notes says that not every file could be noted.
- When the end of an entry cannot be written, it later reads as stopped, with the files that were changed.
- A power cut between the change of a file and the transaction leaves one file without a note at most. The next run finds that file and settles its baseline.

## Runs that did nothing (C5)

A run without a change and without a new question is not kept when it was complete. It is not kept either when it only skipped or held what the listed run before it had
skipped or held, for the same reasons. A run that failed or was stopped always stays.
A file that is left by run after run is one row in `history_left`, with the first and the last entry. After an answer the same files are news again.

## After 90 days (C3)

`DeleteOld` runs with the hourly look.

| Deleted | Never deleted |
|---|---|
| entries that started more than 90 days ago, with their files | the last run and the last finished run of each link |
| rows of `run` of that age, except those on the right | the last success of a link, and since when a drive is away |

So the status, the reminders and the dates of checkpoints do not depend on the history. The file of the database does not get smaller; the room is used again.

## Size and time

A made-up run of 50,000 files on the Mac the code was written on, with the file system of the tests:

| | Without history | With history |
|---|---|---|
| the whole run | 224.0 s | 204.9 s; the difference is noise |
| only what the store writes | 2.6 to 3.0 s | 3.0 to 3.1 s |
| the database afterwards | 13.0 MB | 16.8 MB, about 76 bytes for each file |

Listing the 50,000 files of the entry took 24 ms, finding one 35 ms, and deleting the entry 24 ms. The names of a run are not limited, so a first run of 500,000 files adds
about 38 MB by this measure. A test searches among 500,000 files and fails above 2 seconds (C4).

## The page

- The search waits for a pause in typing and reads at most 5,000 files. It takes a part of the path in any case, and also finds runs by the name of the task, folder or drive.
- The choice of a task has the present names. A task that was removed is listed with its last name.
- Times are in the time zone of the computer. "Save as a file…" writes the full date in each line, and only the rows that are listed.
- The page reads when it is opened. What happens while it is open is listed the next time.
