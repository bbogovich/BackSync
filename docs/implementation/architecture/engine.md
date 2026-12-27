# Engine

Realizes A-CORE-1, A-SCAN-1 and A-COPY-1 in `src/BackSync.Core`; implements R-SCN-001, R-CPY-001,
R-CPY-002, R-CPY-003, R-SYN-001, R-SYN-002, R-SYN-003, R-BAK-001,
R-BAK-002, R-SAF-001 and R-SAF-002.

```mermaid
flowchart LR
  O[(Original)] -->|FolderLister| S[FolderScanner]
  B[(Backup)] -->|FolderLister| S
  S -->|two scans| P[BackupPlanner]
  P -->|plan| E[SyncEngine]
  R[DriveRoom] -->|free room| E
  E --> M[FileMover]
  M -->|copy, check, rename| B
  M -->|earlier version| K[SetAsideStore]
  K --> A[(.backsync/removed)]
```

`SyncEngine` is one partial class. `SyncEngine.cs` holds the types of a result, the backup run and what both kinds of
run use; `SyncEngine.TwoWay.cs` holds `RunSync` and what only two folders need; `SyncEngine.LargeChanges.cs` looks
again at a large change and answers it; `SyncEngine.Setup.cs` measures and compares at setup.

| Symbol | What it does |
|---|---|
| `FolderLister` | lists one folder: names, sizes, times, attributes, and which items are links. It opens no file. `WindowsFolderLister` in `src/BackSync.Windows` adds the question to Windows whether a reparse point is a link |
| `FolderScanner` | walks through a place with a lister and decides what is an entry, what is skipped with a reason, and what is left out. See [listing](#listing-r-scn-001) |
| `BackupPlanner.Plan` | a pure function of two scans. It plans to make a folder, to copy, to replace, to set a time and to remove; an action has no side, because it always concerns the backup (R-BAK-001.C1). See [backup](#backup-r-bak-001) |
| `SyncEngine.RunBackup` | scans, plans, deletes leftovers, checks the room and carries the plan out; it reports progress, goes on after a file that fails, and stops when asked, after the current file when [a drive is to be unplugged](unplugging.md), or when [a place is gone](watching.md#losing-a-place-during-a-run-c8) |
| `SyncPlanner.Plan` | a pure function of two scans and the baseline. Its steps name the side they change. See [two-way sync](#two-way-sync-r-syn-001-r-syn-003) |
| `SyncEngine.RunSync` | scans both sides, plans, and carries the steps out one by one; the baseline follows each. Until the [first match](#first-match-r-syn-002) is completed it asks first |
| `SyncEngine.Look` | the part of both runs from the scans to the plan and the question that comes first; [the preview](preview.md) uses the same |
| `SyncMatch` | what a run needs to know about the first match: whether it is done, the name of the second place, and the answer, if there is one. `MatchComparison` is the question, `MatchAnswer` the choice with the comparison it was made on, `MatchRules` what the planner does with them |
| `FileQuestions`, `WaitingFiles` | the questions about files: the first keeps them during a run, the second shows them and takes the answers. See [files in question](#files-in-question-r-saf-001) |
| `LargeChangeCheck` | whether a planned run removes or replaces unusually much, and what waits for the user. `LargeChange` is the question, and also the answer to go ahead. See [large changes](#large-changes-r-saf-002) |
| `RunMeter` | counts the files and bytes done and to do, for the progress of a run |
| `putsOff` | asked with the size before each copy: true leaves the file as `SavesPower`, for [the battery](running.md#the-battery-r-run-001c6) |
| `SyncEngine.Scanned` | tells how long the scan of both sides took, for [the time of the next one](changes.md) |
| `SyncEngine.PutBack` | copies the files of such a question back to where they are gone or changed |
| `StoredTask` | one task of the store: at each run it asks for [the places](places.md), runs the engine for [each destination](#several-destinations-r-bak-002), as a backup or as a two-way sync, and records the start, each copy and the result. Once a day it has old set-aside files deleted on both sides, and it works out which to offer when a drive is full. Each run takes a turn from [the scheduler](running.md), which keeps apart two runs that could get in each other's way |
| `SyncEngine.Measure`, `Compare` | what [the setup](places.md#setting-up-a-task-tasksetup) shows before a task exists: files, size, free and missing room, the first file that is too large, online-only files, and the comparison of two folders. They write nothing |
| `FileMover` | the only code that changes a user's files or reads their contents. See [copying](#copying-r-cpy-001). It also writes the markers |
| `SetAsideStore` | the files that were replaced or removed: keep, list, bring back, delete. See [setting aside](#setting-aside-r-cpy-002) |
| `DestinationFiles` | the changes that the two above make: create a file, set its time, move it, delete it, delete an empty folder. The tests replace it with one that fails after any number of bytes |
| `PathNames` | which paths are one path, for the planners, the engine and [the store](store.md) |
| `WindowsNames.Find` | the first name in a path that Windows does not allow, and why |
| `DriveFormats.LargestFile` | the largest file that a format can hold |
| `InUseRetries` | the timer that asks for another run after 1, 5 and 15 minutes while files are in use |
| `IDriveRoom` | the free room and the size of a drive. `WindowsDriveRoom` in `src/BackSync.Windows` asks `GetDiskFreeSpaceExW`, which also answers for network addresses. Without an answer nothing is held back. `FormatOf` names the format of the drive, by `GetVolumeInformationW` |

## Listing (R-SCN-001)

| Found | In the scan | Then |
|---|---|---|
| a file or folder | an entry with size, time in UTC and attributes (C1) | compared with the other side |
| a name that is [left out](settings.md#files-to-leave-out-r-scn-001c3-c8-c10), in any case; a folder with all that is in it | only its path, as left out (C3, C8, C10) | not touched on either side, and not counted as skipped |
| a link: symbolic link, junction, disk mounted in a folder | skipped, `Link` (C4) | not followed; what has this path on the other side stays |
| a file with the attribute offline, recall on open or recall on data access | skipped, `OnlineOnly` (C5) | not opened, because reading would download it; its copy stays |
| a folder that cannot be listed completely | the folder, and skipped, `Unreadable` (C2) | nothing is planned for what is below it |
| the place itself cannot be listed | the place is absent, never empty | the run fails and nothing is copied |

**OneDrive marks all its files and folders as reparse points**, also those that are on the computer, and .NET shows
links in the same way. `WindowsFolderLister` therefore reads the tag of each reparse point with `FindFirstFileW`, which
does not open the file: only a tag with the "name surrogate" bit is a link (C9). If Windows gives no answer the item
counts as a link, so that nothing is concluded from it. On other systems every reparse point is a link.

Long paths (C6) work without a setting in Windows: .NET, and `WindowsFolderLister` itself, put `\\?\` before the path.

## Copying (R-CPY-001)

1. The original is opened so that others may read, rename or delete it, but not write. If another program has it open for
   writing, Windows refuses, and the file is skipped as `InUse` (C4).
2. The bytes go to `<name>.backsync-part`, and are counted and fingerprinted as they are read and as they are handed to
   the drive. The original is closed as soon as it is read (C5); then the copy is flushed through to the drive.
3. Length and SHA-256 are compared (C2). This shows an error of the program or a file cut short. It does not show a drive
   that stores something else than it was given: that is what a [check of the drive](checking.md) is for.
4. The copy gets the original's time, and the time the drive then reports goes into the baseline with the fingerprint (C3).
5. The earlier version is set aside, and the copy gets the real name (C1). If that fails, the earlier version is put back.

A power cut in the middle of step 5 leaves no file under the real name for the moment. The earlier version is then among
the set-aside files, and the next run copies the file again. V1 holds: there is never a half-written file under a real name.

**Room.** Before a run the engine adds up the most room the plan takes at any moment. If that would leave less than 1 GB
or 1% free, nothing is copied and the result names the missing amount (C8). It asks again before each file, because
others use the drive too (C7, C9).

**Tries.** The times of C4 count from the end of the run that found the file. One that passes during a run is made up for
right after it. Each try is a whole run, so it also copies what else has changed.

## Names, sizes and formats (R-CPY-003)

```mermaid
flowchart LR
  N[New name] --> W{Allowed by Windows?} -->|no| S[Skipped: NameNotAllowed]
  W -->|yes| Z{Fits the format?}
  C[Changed file] --> Z
  Z -->|no| T[Skipped: TooLarge]
  Z -->|yes| K[Copied, under the destination's spelling if it has one]
```

- **One path** (C4): `PathNames` compares in Unicode form C and without upper and lower case. Both planners, the engine
  and the key in the store use it.
- **Spelling** (C8): `PlanAction.Target` and `SyncStep.TargetPath` say how the destination spells the path. What is
  there keeps its name, and a new file goes into the folder that is there under its own name (`Paths.SpelledIn`).
- **Names** (C1): the [rules of Windows](https://learn.microsoft.com/en-us/windows/win32/fileio/naming-a-file) are
  written out in `WindowsNames`. Only what is new at the destination is checked.
- **Below a folder that is skipped** (C6) a backup reports each item, a two-way sync only the folder.
- **Sizes** (C2, C5): a format that begins with "FAT" holds files up to 4 GB less one byte; every other one, and an
  unknown one, has no limit. The page of Microsoft gives the limit of FAT32 as 4 GB; that it is one byte less was not
  checked against a source.
- **Never taken for deleted** (C7): a backup blocks the path, like one that a scan skipped. A two-way sync leaves its
  baseline as it was, so the next run comes to the same result.
- **At setup** (C3, C11): `SyncEngine.Measure` names the largest file for the setup, and `StoredTask.AddDestination` refuses the folder with
  `PlaceRefusal.FileTooLarge` before the marker is written. The original is listed for it only when the format has a
  limit. [The page of a task](app.md#the-page-of-a-task-scr-task-01) reaches it through `TaskSetup.Add`.

## Setting aside (R-CPY-002)

```text
.backsync/removed/
  2026-12-26 14-05-09Z/photos/a.jpg     the file, moved there
  2026-12-26 14-05-09Z.jsonl            one line for each file: path, time, task, reason, days, own days or not
```

- The line is written through to the drive before the file is moved, and never changed. A line without a file is ignored,
  and so is a torn one.
- The drive may be written to by others, so a path from a line is used only if it stays in its folder, passes no link and
  is not one of BackSync's own files (C8).
- Expiry uses the task's days as they are now, and the days in the line when the task is gone or keeps nothing now (C9).
- **Files with days of their own** stay 30 days at least, whatever the task keeps now: what an answer about a file, "Put
  them back", a first match (reason `Matched`) or bringing a file back set aside. `SetAsideRule.AtLeastThirtyDays` makes the
  rule for them, and `HasOwnDays` in the line says so (C3).
- Lines of earlier versions have no `HasOwnDays`. Unless the reason tells, the longer of the line's days and the task's counts,
  so an ordinary file from before may stay longer than its task says, but none goes early. A line without days counts as 30;
  one without a time is ignored, and its file stays in the folder.
- A read-only file is moved or deleted like any other.
- When the drive is full, `StoredTask` offers the oldest files that together make up for the missing room, or none when
  all of them would not. Only the button on Home deletes them (C5).

## Backup (R-BAK-001)

**Order of a run**

1. Both sides are scanned. If one is absent, the run fails and nothing is planned.
2. On the first run only: files of the same size with different times are read and compared, then the run may be
   [held](#the-first-run-c7-c9).
3. A [large change](#large-changes-r-saf-002) is held.
4. Leftovers are deleted in the backup, and the room is checked.
5. Whatever is in the way because it is a file on one side and a folder on the other is cleared (C11).
6. Folders are made, files are copied and replaced, then files that the original lacks are removed, and their folders
   from the deepest up (C4).
7. Folders get the original's times last, because each change in a folder changes its time (C13). If a time cannot be
   set, nothing is reported and the next run tries again. The time of the chosen folder itself is not set.

**Before each action** the path is looked at again on both sides. If it differs from the scan, it is skipped as
`ChangedSince` (C12). This also keeps a file that became online only meanwhile from being downloaded. A change in the
short time between this look and the action is not noticed.

**Every removal goes through `FileMover.RemoveFile`**, which moves the file to the set-aside files, or deletes it when the
task keeps nothing. A file that cannot be moved there stays and is reported.

**What stays** (C10): anything at or below a path that either side skipped or left out, or that has two names on one side
differing only in case or Unicode form. The folders above it stay too. So a `Thumbs.db` keeps its folder in the backup when the
original no longer has that folder.

**Many removals at once** are held until the user answers, see [large changes](#large-changes-r-saf-002).

### The first run (C7, C9)

```mermaid
flowchart LR
  S[Scan both] --> C[Compare same sizes] --> Q{Files to replace or remove?}
  Q -->|none| R[Run]
  Q -->|all in the answer| R
  Q -->|others| H[Held: nothing changed]
  H -->|button on Home| S
```

- `M-LNK-1.F5` says whether a link was matched. Until then `RunBackup` gets a `FirstMatch` with the answer, if there is
  one.
- The answer is the list of files that was asked about (`HeldChanges`). A file that is not in it, or has another size or
  time by now, makes the run ask again.
- Files with equal contents are kept. They only get the original's time, and their hashes go with the answer, so that
  they are not read a second time.
- The link counts as matched once the files that are kept have their times and are in the baseline, before anything is
  replaced or removed. A run that is cut off after that is finished by the next one without a question.
- `StoredTask.Agree` keeps the answer in memory only. After a restart the next run asks again.
- Earlier versions never marked a link as matched, so the first run of this version asks once if it has something to
  replace or remove.

## Several destinations (R-BAK-002)

```mermaid
flowchart LR
  O{Original there?} -->|no| N[Nothing starts]
  O -->|yes| A[First link] -->|copied, failed, held or away| B[Next link] --> E[End]
  A -->|the user stops| E
```

Each destination is a link with its own baseline, last run, last success, reminder time and first match.
`StoredTask.Run` goes through them in the order of the task, one after the other (C6), and gives one `DestinationRun` for
each: a `RunResult`, or the error that ended it. So an error stays with its destination (C2). A drive that is unplugged
ends only its own run.

- **A drive that returns** needs nothing special: a backup is planned from two scans, not from what the other drive
  received (C3).
- **`StoredTask.AddDestination`** adds a link and leaves the others alone (C4). It refuses a folder that the task has
  already (`PlaceRefusal.AlreadyUsed`, C8), and one that [cannot work](places.md#folders-that-cannot-work-together-r-saf-003)
  with the folders of this or another task, before anything is written to it. The page of a task calls it through `TaskSetup.Add`.
- **The reminder time** starts at 7 days, or 45 when the drive is known as kept somewhere else (`Drive.OffSite`, C5).
- **A link is changed alone.** What a run writes to its link is put into the task as it is stored at that moment, so a
  destination added during the run is not lost.
- **The first run** asks for each destination, and the answer counts for that one only (C7).

**An original that was emptied but keeps its marker** (R-SAF-002):

| Drive | What happens |
|---|---|
| present, matched before | nothing is changed; the run is held, with a question of its own |
| away, matched before | it keeps its files; the first run after it is back is held, whatever was answered for another drive |
| present, never matched, with files in it | nothing; the question of the first run |

## Two-way sync (R-SYN-001, R-SYN-003)

```mermaid
flowchart LR
  A[(Side A)] -->|scan| P[SyncPlanner]
  B[(Side B)] -->|scan| P
  L[(Baseline)] --> P
  P -->|questions, skipped| R[RunResult]
  P -->|steps| E[SyncEngine.RunSync]
  E -->|look again, then change| M[FileMover]
  E -->|after each step| L
```

Each file is compared with the baseline of its own side, never with the time of the other side, so a wrong clock does
no harm.

**Order of a run**

1. Both sides are scanned. If one is absent, the run fails and nothing is planned.
2. Entries that are gone from both sides leave the baseline. A [large change](#large-changes-r-saf-002) on either side
   holds the whole run. Only then are leftovers deleted, on both sides.
3. The room is checked for each side. If one lacks room, nothing is copied to either.
4. Folders that both sides already have go into the baseline.
5. The steps: make folders, compare, copy, remove files, remove folders from the deepest up (R-SYN-003.C6).

**Each step** first looks at the path again on both sides (`IScanner.Find`). If anything differs from the scan, the path
is skipped as `ChangedSince`. After the step the baseline of the path is written. A change in the short time between this
look and the step itself is not noticed; the file it was made to is then set aside like any other, unless the task keeps
nothing.

**Equal sizes** on two changed files are planned as a comparison: both are read, and equal contents are only recorded.

**What is not touched.** A path that is skipped on either side, is in question, or has two names on one side that differ
only in case is left alone with all that is in it, and keeps its baseline. The folders above it stay. A name that is
[left out](settings.md#when-the-list-changes-c11) is left alone too, but its baseline is forgotten, so it is matched anew when it comes off the list.

**A file that is missing because of a cut-off run.** Step 5 of copying sets the earlier version aside and then names the
new one. If the run ends between the two, the file is missing on that side, which looks like a deletion. The
`.backsync-part` file beside it shows that it was not one: the planner takes the file out of the baseline, and so it is
copied as new (R-SYN-003.C7).

The tests end a run before each change to a file, a folder or the baseline, start again, and compare the result with that
of an uninterrupted run. They do so inside one process: they do not end it, and do not cut the power. Writing the record
of a set-aside file is not a point of its own.

## Files in question (R-SAF-001)

An `OpenQuestion` holds the two versions as they were found: size, time and whether they are there. It is stored, at most one
for each link and path. Its id stands for these versions, so new versions get a new id and no answer.

| At a run, the path | What happens |
|---|---|
| is in question, without an answer | nothing changes on either side, and neither file is read again |
| differs from what was shown | it is asked again, also when one side went back to what it was |
| is equal on both sides, or gone from both | the question is withdrawn |
| has an answer to exactly these versions | the answer is carried out, and the question is removed |
| has an answer, but a side is away or the run stops before | the answer is kept |
| was skipped on a side | nothing; it is never taken for deleted |

**Answers.** "First" and "second" set the other version aside and copy the chosen one. "Both" renames the second one as a
first match does. "Delete" sets the one that is left aside. What an answer sets aside is kept for
[30 days at least](#setting-aside-r-cpy-002).
It is not counted as a [large change](#large-changes-r-saf-002). During a first match answers wait.

**A file on one side and a folder on the other** cannot both stay. The state of the folder is the size of all in it and the
latest time. If the folder is not chosen, what is in it is set aside file by file. If something in it was skipped or left out,
the folder stays, the path is reported as `FileAndFolder`, and the answer is kept.

If a step of an answer fails, its later steps are not done. A run that ends anywhere in an answer loses no version; a
folder answer that is cut off is asked again. Tests end a run before each change, and give random answers over random runs.

`WaitingFiles.Look` finds the files that wait and looks at each on both sides. `Answer` looks once more and refuses when a
version has changed. A file that seems gone, and what is in a folder, are left to the run to find out.

## First match (R-SYN-002)

```mermaid
flowchart LR
  S[Scan both] --> C[Compare same sizes] --> Q{Files on both sides?}
  Q -->|no| P[Plan without a baseline]
  Q -->|yes, no answer| H[Held: RunResult.Comparison]
  Q -->|yes, answer| P
  H -->|MatchAnswer| S
  P --> R[Run the steps] --> D[Completed]
```

It is a run of `SyncEngine.RunSync` like any other, with an empty baseline. What is on one side only is then new, never
deleted, so no removal can be planned (C1). The rest differs from a usual run in these points:

- **What is read.** Files of equal size whose times differ by more than 2 seconds are read before anything else
  (`CompareContents`, shared with the first run of a backup). The hashes go with the answer, so they are not read again. A
  file that cannot be read counts as different.
- **The question.** The run ends as `Held` and changes nothing. A skipped item counts as a file: a folder that could not be
  read is not an empty one (C10).
- **The answer covers the versions that were shown** (C11). A differing file that is new, or has another size or time by
  now, becomes a question. New files on one side only are copied.

| Choice | A file that differs |
|---|---|
| `Newer` | the later version replaces the other; a question when the times are 2 seconds or less apart (C6) |
| `First`, `Second` | the version of that side replaces the other |
| `Both` | see below |
| `OneByOne` | a question; everything else is carried out (C8) |

**Both** (C7) is one step, `StepKind.KeepBoth`: the second side's version is copied under its new name to the first side, then
to its own side, and only then does the first side's version take the old name, which sets the second one aside once more.
If a copy fails, both versions still have their names. A name is taken when anything has it on either side, also a file
that was skipped. The one exception is a file of the size and time of the second side's version: that is what a match
that was cut off has left, and it is used.

**Completed** (C12) is written in two places: `M-LNK-1.F5`, and an entry with an empty path in the baseline of the link. If
the baseline is lost, that entry is too, and the next run is a first match again (C9). `SqliteStore.SaveTask` deletes
the baseline of a link when its destination or the task's original folder becomes another place.

**Ended before that** (C13), the next run removes what was recorded from the baseline and starts again: it asks again when
both sides hold files. What was copied already is the same on both sides by then. Without this, a file that was
copied and then deleted by the user on one side would be taken for a deletion.

The tests end a match before each of its changes, for each choice and with a task that keeps nothing, and go through
5,000 random pairs of folders with files that cannot be read. As for the two-way sync they do so inside one process.

## Large changes (R-SAF-002)

```mermaid
flowchart LR
  P[Plan] --> C{Unusually much on one side?}
  C -->|no| R[Run]
  C -->|yes, and the answer covers it| R
  C -->|yes| H[Held: nothing changed, files marked as waiting]
  H -->|go ahead| P
  H -->|put them back| B[PutBack] --> P
  H -->|hourly look: it is gone| W[Question withdrawn]
```

The check looks at a plan, so it is the same for a backup and for both directions of a two-way sync. It holds a side when
one of these is true and the run would remove or replace at least one file there:

- the other side has no file any more (C2), so one file is enough in a small folder;
- the files of this run and those of the last hour are at least 20, and at least a quarter of the files in the baseline
  (C1, C3);
- one of the files already waits for an answer (C9).

| Case | What happens |
|---|---|
| files changed only in the backup | restored without a question, and not counted (R-BAK-001.C5) |
| files only the backup has | counted as removed (C11) |
| the backup is empty, the original full | filled again without a question |
| 15 files on each side of a two-way sync | not added up; neither side is held |
| the first match | has its own question; what it covers is not counted |

- **What is stored** is a list of the files of the last hour and one of those that wait (M-LNK-1.F8, F9), in
  [the store](store.md). So the count and the hold survive a restart. The question itself is worked out from the folders.
- **The answer** (`StoredTask.Agree`) is in memory, for one destination, and used up by the next run that reaches its
  end or is held. It covers a file as it was shown; if more than a tenth are others, or the side is empty since, the run
  asks again (C6).
- **The hourly look** (`SyncEngine.LookAtBackup`) scans and plans but changes no file. It is done only for a destination
  that is held, and what it finds is dropped when a run has started meanwhile.
- **Put them back** copies through `FileMover`, so each file is checked before it gets its name, and a present version is
  set aside in the original, for [30 days at least](#setting-aside-r-cpy-002). A file that is already back is passed over; one that changed on either
  side since the question is left and reported. The baseline follows each file. When it is stopped, or a file fails, the
  next run is held for what is missing (C13).
- **Files of the last hour that are already gone** from the backup are not put back. They are in its set-aside files (C12).
- **An interrupted first run** that still has many files to replace can be asked about once more, as a large change.

## Decisions in the code

- **The engine never makes the root of a backup.** One that is missing at the start of a run ends the run as failed.
- **The same or different** is decided by size and modified time, with 2 seconds of tolerance because FAT and exFAT
  store times less exactly. Upper and lower case are the same path, and so are the two Unicode forms.
- **Leftovers** of a backup are deleted in the backup only. A file named `*.backsync-part` in the original is not touched, and not copied.
- **The baseline** is written after each copy, so a run that is cut off loses nothing it did. A removal
  takes the file out of it. A backup is planned without it, but its number of files is what a large change is measured by; a two-way sync needs it.
- **A path that is a file on one side and a folder on the other** changes places in a backup, and is a question in a
  two-way sync.
- **Folders have no size or time in the baseline**, only the fact that both sides had them.
- **A change of only upper or lower case**, or of only the Unicode form, in a name is not carried over to the backup.

## Status and lateness (R-HLT-001)

Realizes the status of A-HLT-1. `LinkHealth` holds only functions of `LinkFacts` and the time, so the tests need no clock
that runs.

| Symbol | What it does |
|---|---|
| `LinkStatus` | the words of ST-1 in the order of ST-1.V1, so the most serious status is the smallest value |
| `LinkFacts` | what is known of a link: when it was made, its last success, last run and last reminder, which folders are away, whether it is paused or running |
| `LinkHealth.StatusOf` | the first status that applies (C1, C3) |
| `LinkHealth.Overall` | the most serious one of the links that are not paused (C4) |
| `LinkHealth.ShouldRemind` | whether the user is told now that the link is late (C6) |
| `StoredTask.Facts` | reads the facts of each link from the store; with `look` it also looks for the folders |

A run is stored as stopped until it ends (M-RUN-1.I1). While one is going on, `Facts` therefore gives the run before it.
A run that left files as they are has finished, so the link is not "No backup yet", but it is no success: the link still
becomes late (C2). Names that are left out do not count (C7).
