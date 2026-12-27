---
title: "Data model"
spec_version: 0.4.33
status: draft
updated: 2026-12-27
page_id: ARCH.2
---

# Data model

What BackSync remembers between runs. The baseline, `M-FIL-1`, is the most important entity: it is the memory of what both sides held when they last agreed.

```mermaid
erDiagram
  Checkpoint {
    guid checkpointId PK
    string taskName
    datetime taken
    boolean finished
    integer fileCount
    integer totalSize
    list files
    list skipped
    guid taskId
  }
  Drivecheck {
    guid targetId PK
    datetime started
    string part
    string path
    integer files
    integer bytes
    integer unjudged
    integer totalFiles
    integer totalBytes
    optional last
    datetime reminded
  }
  Damagedcopy {
    string part PK
    string path PK
    string taskName
    datetime taken
    string folder
    enum reason
  }
  Drive {
    guid driveId PK
    string name
    string partitionName
    string partitionSerial
    string hardwareSerial
    string model
    string format
    integer size
    boolean offSite
    string lastLetter
    list leftAlone
  }
  Baselineentry {
    string path PK
    boolean isFolder
    integer sizeA
    datetime timeA
    integer sizeB
    datetime timeB
    string hash
    A broughtBack
  }
  Historyentry {
    integer entryId PK
    enum kind
    datetime started
    datetime ended
    string names
    enum result
    integer copied
    integer replaced
    integer removed
    integer skipped
    integer asked
    integer missing
    string answer
    datetime awaySince
  }
  Link {
    guid linkId PK
    integer remindDays
    datetime lastSuccess
    datetime lastRun
    boolean matched
    datetime created
    datetime lastReminded
    list recentChanges
    list waitingFiles
  }
  Place {
    guid placeId PK
    string name
    enum kind
    string location
    datetime lastSeen
    bool hasMarker
  }
  Question {
    guid questionId PK
    enum kind
    string path
    datetime raised
    string stateA
    string stateB
    enum answer
  }
  Fileofanentry {
    string path
    enum action
    string reason
    enum side
  }
  Run {
    guid runId PK
    datetime started
    datetime ended
    enum result
    integer copied
    integer replaced
    integer removed
    integer skipped
  }
  Settings {
    datetime pausedSince
    boolean pauseReminded
    boolean easyOnBattery
    integer keepDays
    boolean leaveOutTemporary
    string__ leaveOutNames
    guid computerId
  }
  Task {
    guid taskId PK
    string name
    enum purpose
    enum mode
    enum repeat
    integer keepDays
    string__ exclude
    boolean paused
  }
  Drivecheck ||--o{ Damagedcopy : "damaged"
  Historyentry ||--o{ Fileofanentry : "files"
  Historyentry ||--|o Link : "link"
  Link ||--|| Place : "destination"
  Link ||--o{ Baselineentry : "baseline"
  Link ||--o{ Run : "runs"
  Place ||--|o Drive : "drive"
  Question ||--|o Link : "link"
  Fileofanentry ||--|| Historyentry : "entry"
  Run ||--|| Link : "link"
  Task ||--|| Place : "source"
  Task ||--|{ Link : "links"
```

#### M-PLC-1 — Place

A folder with an identity. The marker is the file `.backsync/place.json` in the folder. An original that cannot be written to has none, and is known by its path alone.

**Level.** entity · **Realizes.** F-PLC-1

| | Statement |
|---|---|
| F1 | placeId: guid · key — also stored in the place's marker |
| F2 | name: string — the friendly name |
| F3 | kind: enum — computer, network or drive |
| F4 | location: string — a path for computer and network; for a drive, the path below its root |
| F5 | lastSeen: datetime · optional — when it was last present |
| F6 | hasMarker: bool — false for an original that cannot be written to |
| R1 | drive: → M-DRV-1 (0..1) — for kind drive |
| I1 | A location MUST NOT contain a drive letter when kind is drive |
| I2 | A location on a mapped drive letter MUST be stored as the network address when Windows can name it |

---

#### M-DRV-1 — Drive

The marker is the file `.backsync-drive/drive.json` in the drive's root.

What was left alone is remembered with the known drive that it resembled, so that the question is not asked again.

**Level.** entity · **Realizes.** F-PLC-2

| | Statement |
|---|---|
| F1 | driveId: guid · key — also stored in the drive's marker |
| F2 | name: string — the friendly name |
| F3 | partitionName: string — the Windows label when last seen; for people |
| F4 | partitionSerial: string — the serial number of the file system |
| F5 | hardwareSerial: string · optional — as reported by the drive or its case |
| F6 | model: string · optional — as reported by the drive or its case |
| F7 | format: string — NTFS, exFAT or FAT32 |
| F8 | size: integer — bytes |
| F9 | offSite: boolean — kept somewhere else |
| F10 | lastLetter: string · optional — shown as a hint only |
| F11 | leftAlone: list — marker and serial numbers of connected drives that the user said are not this one |
| I1 | partitionName and lastLetter MUST NOT take part in recognition |

---

#### M-TSK-1 — Task

What the user calls a task.

**Level.** entity · **Realizes.** F-MIR-1, F-BAK-1, F-CHK-1

| | Statement |
|---|---|
| F1 | taskId: guid · key |
| F2 | name: string — shown to the user |
| F3 | purpose: enum — same, backup or checkpoint |
| F4 | mode: enum — automatic or onRequest |
| F5 | repeat: enum · optional — week, month or quarter, for a checkpoint |
| F6 | keepDays: integer — 0, 7, 30 or 90; how long files are set aside |
| F7 | exclude: string[] — name patterns of this task alone; stored, but nothing sets or applies it: the names to leave out hold for all tasks (M-SET-1.F6) |
| F8 | paused: boolean |
| R1 | source: → M-PLC-1 (1) — the original, or the first folder |
| R2 | links: → M-LNK-1 (1..*) — the other sides |
| I1 | A task with purpose same or checkpoint MUST have exactly one link |

---

#### M-LNK-1 — Link

A source and one destination. Two backup drives are two links with separate memories.

**Level.** entity · **Realizes.** F-BAK-2, F-HLT-1

| | Statement |
|---|---|
| F1 | linkId: guid · key |
| F2 | remindDays: integer — 7, 14, 30, 45 or 90 |
| F3 | lastSuccess: datetime · optional — end of the last complete run without skipped files |
| F4 | lastRun: datetime · optional |
| F5 | matched: boolean — whether the first match has been done |
| F6 | created: datetime — counts for the lateness while there is no last success |
| F7 | lastReminded: datetime · optional — when the user was last told that the link is late |
| R1 | destination: → M-PLC-1 (1) |
| R2 | baseline: → M-FIL-1 (0..*) |
| R3 | runs: → M-RUN-1 (0..*) |
| F8 | recentChanges: list — path, side and time of each file that runs of the last hour have removed or replaced |
| F9 | waitingFiles: list — path and side of each file that waits for the answer to a large change |
| I1 | Each link MUST have its own baseline |

---

#### M-FIL-1 — Baseline entry

Sizes and times are kept for each side separately, so that times are only ever compared with an earlier time from the same side.

**Level.** entity · **Realizes.** F-MIR-1

| | Statement |
|---|---|
| F1 | path: string · key — relative, with "/" between folders |
| F2 | isFolder: boolean |
| F3 | sizeA: integer — bytes on the source side; -1 after a file was put back there, so that it counts as changed |
| F4 | timeA: datetime — modified time on the source side, UTC |
| F5 | sizeB: integer — bytes on the destination side; -1 as for F3 |
| F6 | timeB: datetime — modified time on the destination side, UTC |
| F7 | hash: string · optional — SHA-256 of the contents |
| F8 | broughtBack: A &#124; B · optional — the side to which the user has put the path back since then; it is new for the other side, and not deleted |
| I1 | An entry MUST describe a state in which both sides had the same contents |
| I2 | Paths that differ only in upper and lower case MUST be the same entry |

---

#### M-QUE-1 — Question

Something that waits for the user.

A question about a drive has no meaning once the drive is unplugged, so it is worked out at each look. Two connected
drives with the same marker are one question of this kind; unplugging one of them answers it.

A question about a file is stored until it is settled. Its id stands for the two versions that were shown, so an answer
that names an old id is refused.

**Level.** entity · **Realizes.** F-SAF-1, F-SAF-2

| | Statement |
|---|---|
| F1 | questionId: guid · key |
| F2 | kind: enum — twoVersions, editedAndDeleted, largeChange or unsureDrive |
| F3 | path: string · optional — the file concerned |
| F4 | raised: datetime |
| F5 | stateA: string · optional — size and time on the source side when asked; empty when nothing is there |
| F6 | stateB: string · optional — size and time on the destination side when asked; empty when nothing is there |
| F7 | answer: enum · optional — first, second, both, delete, proceed or putBack |
| R1 | link: → M-LNK-1 (0..1) |
| I1 | There MUST be at most one open question for each link and path |
| I2 | A question of kind unsureDrive MUST be worked out from the drives that are connected, and not stored |
| I3 | A question of kind largeChange MUST be worked out from the folders and M-LNK-1.F9, and neither it nor its answer is stored |
| I4 | A question of kind twoVersions or editedAndDeleted MUST get a new questionId and lose its answer when a state changes, and MUST be removed once it is answered and carried out, or withdrawn |

---

#### M-RUN-1 — Run

One pass over one link.

The status, the reminders and the dates of checkpoints follow from it. What the run did to each file is in the history (M-HIS-1), which is apart from it and goes after 90 days.

**Level.** entity · **Realizes.** F-HLT-2

| | Statement |
|---|---|
| F1 | runId: guid · key |
| F2 | started: datetime |
| F3 | ended: datetime · optional |
| F4 | result: enum — complete, completeWithSkips, stopped, failed or held |
| F5 | copied: integer |
| F6 | replaced: integer |
| F7 | removed: integer — kept in the entry of the history (M-HIS-1.F9) only |
| F8 | skipped: integer · optional — files and folders left as they are; unknown for runs of layouts before 3 |
| R1 | link: → M-LNK-1 (1) |
| I1 | A run without an end time MUST be read as stopped after a restart |

---

#### M-HIS-1 — History entry

Something that happened, for the history (R-HLT-002). It keeps the names of that day, because tasks and drives are changed and removed.

It is apart from the run (M-RUN-1), from which the status follows and which outlives it.

**Level.** entity · **Realizes.** F-HLT-2

| | Statement |
|---|---|
| F1 | entryId: integer · key — a later entry has a higher one |
| F2 | kind: enum — run, putBack, restore, undo, fileAnswer, agreed, matchAnswer, driveAnswer, driveLeft, driveBack, placeLeft, placeBack, check or repair |
| F3 | started: datetime |
| F4 | ended: datetime · optional — empty while it is going on |
| F5 | names: string — of the task, and of the folders or drives, as they were then |
| F6 | result: enum · optional — as M-RUN-1.F4 |
| F7 | copied: integer — of a check, the files that were compared |
| F8 | replaced: integer |
| F9 | removed: integer |
| F10 | skipped: integer — of a check, the damaged files; of a repair, those that were left |
| F11 | asked: integer — of a check, the files that could not be compared |
| F12 | missing: integer — the bytes that were missing when there was no room |
| F13 | answer: string · optional — with the file it was given for |
| F14 | awaySince: datetime · optional — of a drive or computer that is back |
| R1 | files: → M-RIT-1 (0..*) |
| R2 | link: → M-LNK-1 (0..1) — the entry outlives it |
| I1 | An entry without an end that is not going on MUST be read as stopped, with the numbers of the files noted for it |
| I2 | An entry MUST be deleted with its files after 90 days |

---

#### M-RIT-1 — File of an entry

What happened to one file; the source for searching the history.

A file that was changed is noted in the same step as the baseline (M-FIL-1), so that neither is there without the other. A file that was left as it is by run
after run is stored once, with the first and the last of these entries.

**Level.** entity · **Realizes.** F-HLT-2

| | Statement |
|---|---|
| F1 | path: string |
| F2 | action: enum — copy, replace, remove, ask or skip |
| F3 | reason: string · optional — why it was skipped, as a message key |
| F4 | side: enum · optional — source or destination, the side that was written; empty when nothing was |
| R1 | entry: → M-HIS-1 (1) |

---

#### M-SET-1 — Settings

What holds for all tasks together. A pause of one task is a field of that task (M-TSK-1.F8).

**Level.** entity · **Realizes.** F-RUN-1, F-RUN-2, F-SAF-3, F-RST-1

| | Statement |
|---|---|
| F1 | pausedSince: datetime · optional — since when "Pause everything" holds back automatic runs; empty when it does not |
| F2 | pauseReminded: boolean — whether the user was reminded of this pause |
| F3 | easyOnBattery: boolean — whether large copies wait while the battery is low; true to begin with |
| F4 | keepDays: integer — suggested for new tasks (M-TSK-1.F6); 30 to begin with |
| F5 | leaveOutTemporary: boolean — whether temporary and system files are left out; true to begin with |
| F6 | leaveOutNames: string[] — the user's own names to leave out, at most 200 (R-SCN-001.C10) |
| F7 | computerId: guid · optional — tells the copy of this computer from those of others on a drive (R-DAT-001.C9); made when it is first needed |
| I1 | There MUST be exactly one record, made with the store |

---

#### M-CHK-1 — Checkpoint

Stored beside the checkpoint's folder of files as `<yyyy-MM-dd HHmm>.jsonl`: the first line has the fields F1 to F6, F10 and the number of skipped files, and each further line is one file or one skipped path. It is written before the first file is copied, with the paths to come, and replaced as a whole at the end.

**Level.** entity · **Realizes.** F-CHK-1

| | Statement |
|---|---|
| F1 | checkpointId: guid · key |
| F2 | taskName: string |
| F3 | taken: datetime — start of the run |
| F4 | finished: boolean — written last |
| F5 | fileCount: integer |
| F6 | totalSize: integer — bytes |
| F8 | files: list — path, size, time and SHA-256 of each file |
| F9 | skipped: list — path and reason of each file left out |
| F10 | taskId: guid — the task that saved it; only its own checkpoints are listed, and removed when unfinished |
| I1 | The list MUST be stored with the checkpoint on the drive, and MUST be sufficient to restore without the local store |

---

#### M-DCK-1 — Drive check

How far the check of one drive or network place is, and what the last complete one found.

**Level.** entity · **Realizes.** F-HLT-2

| | Statement |
|---|---|
| F1 | targetId: guid · key — of the drive or the network place |
| F2 | started: datetime · optional — of a check that is not complete; empty when there is none |
| F3 | part: string — the backup or checkpoint that it is at; empty at the start |
| F4 | path: string — the last file that was read |
| F5 | files: integer — that were compared so far |
| F6 | bytes: integer — that were read so far |
| F7 | unjudged: integer — the files that could not be compared |
| F8 | totalFiles: integer |
| F9 | totalBytes: integer |
| F10 | last: optional — start, end, files, bytes, damaged and unjudged of the last complete check |
| F11 | reminded: datetime · optional — when the user was reminded |
| R1 | damaged: → M-DMG-1 (0..*) |
| I1 | What was found MUST be written together with the position after it |
| I2 | A check that is complete MUST replace F10 and empty F2, F3 and F4 |
| I3 | A new check MUST delete what the one before had found, and MUST keep F10 until it is complete |

---

#### M-DMG-1 — Damaged copy

A copy on a drive that a check found missing or damaged, as long as nothing was done about it.

**Level.** entity · **Realizes.** F-HLT-2

| | Statement |
|---|---|
| F1 | part: string · key — the backup (M-LNK-1) or the checkpoint (M-CHK-1) |
| F2 | path: string · key — empty when the whole folder is concerned |
| F3 | taskName: string — as it was then |
| F4 | taken: datetime · optional — of the checkpoint; empty for a backup |
| F5 | folder: string — of the checkpoint, below the place on the drive |
| F6 | reason: enum — missing, unreadable, different, differsFromOriginal, folderMissing or listUnreadable |
| I1 | It MUST be deleted when the file was copied again or is found to be right, and MUST NOT be shown when its backup or checkpoint is gone |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.33 | 2026-12-27 | as built (#30): files to leave out and what happens when the list changes, the copy of the settings on each backup drive, loading it on a new computer, about and report |
| 0.4.31 | 2026-12-27 | New M-DCK-1: Drive check; as built (#28): checking a drive, what counts as damaged, copying again, giving way, the reminder; New M-DMG-1: Damaged copy |
| 0.4.30 | 2026-12-27 | as built (#27): the history, its entries, the names it keeps and what is never deleted |
| 0.4.29 | 2026-12-27 | as built (#26): damaged files are put nowhere, live backups are checked against the drive, ticks, undo, another computer's drive, and marks for the tasks |
| 0.4.26 | 2026-12-27 | as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed |
| 0.4.24 | 2026-12-27 | audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded |
| 0.4.20 | 2026-12-26 | as built (#19): questions about files are stored, shown and answered, and an answer counts only for the versions shown |
| 0.4.18 | 2026-12-26 | as built (#18): unusually large changes are held, answered for each drive, and can be put back |
| 0.4.10 | 2026-12-26 | as built (#10): how a drive is recognised, set up, replaced and asked about |
| 0.4.9 | 2026-12-26 | as built (#9): the status is worked out from stored facts and the clock, also during a run and after a restart; a late backup is named and notified |
| 0.4.4 | 2026-12-26 | as built (#4): copied and damaged markers, places without a marker, who writes the marker, and the away state of Home |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.31 | 2026-12-27 | New M-DCK-1: Drive check; as built (#28): checking a drive, what counts as damaged, copying again, giving way, the reminder; New M-DMG-1: Damaged copy |
| 0.4.30 | 2026-12-27 | as built (#27): the history, its entries, the names it keeps and what is never deleted |
| 0.4.29 | 2026-12-27 | as built (#26): damaged files are put nowhere, live backups are checked against the drive, ticks, undo, another computer's drive, and marks for the tasks |
| 0.4.26 | 2026-12-27 | as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed |
| 0.4.24 | 2026-12-27 | audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded |
| 0.4.20 | 2026-12-26 | as built (#19): questions about files are stored, shown and answered, and an answer counts only for the versions shown |
| 0.4.18 | 2026-12-26 | as built (#18): unusually large changes are held, answered for each drive, and can be put back |
| 0.4.10 | 2026-12-26 | as built (#10): how a drive is recognised, set up, replaced and asked about |
| 0.4.9 | 2026-12-26 | as built (#9): the status is worked out from stored facts and the clock, also during a run and after a restart; a late backup is named and notified |
| 0.4.4 | 2026-12-26 | as built (#4): copied and damaged markers, places without a marker, who writes the marker, and the away state of Home |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
