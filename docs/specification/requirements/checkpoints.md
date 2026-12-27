---
title: "Requirements: Checkpoints"
spec_version: 0.4.27
status: draft
updated: 2026-12-27
page_id: REQ.CHK
---

# Requirements: Checkpoints

### R-CHK-001 — Saving a checkpoint

**Requires:** R-CPY-001, R-CPY-003

**Requirement.** A checkpoint is a dated folder with everything in it. Every checkpoint is a full copy.

**Rationale.** The user can open any checkpoint in File Explorer, even years later on another computer. Marking files read-only protects them from being edited by accident.

The drives are exFAT, which has no hard links, and the folders hold a couple of GB (SRC-2). Twelve monthly checkpoints of 2 GB are 24 GB.

An unfinished checkpoint is removed and not completed: files may have changed since, and a checkpoint shows one moment. When its task was removed from BackSync, it stays on the drive, because removing a task deletes nothing (R-RUN-002.C12).

**Verification.** Core tests on real temporary folders, because read-only marks need a real file system.

| | Statement |
|---|---|
| C1 | A-CHK-1 MUST write a checkpoint to `BackSync Checkpoints/<task name>/<yyyy-MM-dd HHmm>/` in the destination, with all files under their own names and paths; the task name is changed where Windows does not allow it for a folder, and a second one in the same minute gets " (2)". |
| C2 | A-CHK-1 MUST copy every file into each checkpoint, and MUST NOT share stored files between checkpoints. |
| C3 | A-UI-1 MUST show how much room one checkpoint needs before the task is created. |
| C4 | A-CHK-1 MUST mark the files of a checkpoint as read-only. |
| C5 | A-CHK-1 MUST write the checkpoint's list, with the SHA-256 of each file, and set finished as the last step. |
| C6 | A-CHK-1 MUST remove an unfinished checkpoint of its own task when its drive is next present, at the latest within an hour or at the next run, and MUST NOT list it or offer it for restoring; it removes only the files that the list names, and nothing in a folder without a readable list. |
| C7 | A-CHK-1 MUST record a file that changed while it was being copied or was in use as skipped, and list it; the checkpoint is finished without it and says how many files it lacks, and the file is not tried again until the next checkpoint. A run that could copy no file, or during which the drive became full, leaves no checkpoint. |
| C8 | No component MUST change or delete a finished checkpoint, except when the user deletes it. |
| C9 | A-CHK-1 MUST compare the needed room with the free room before it starts, and MUST NOT start when it does not fit. |
| V1 | After changing every original file, all fingerprints of an earlier checkpoint are unchanged. |

---

### R-CHK-002 — Repeating checkpoints

**Requires:** R-CHK-001

**Requirement.** Due checkpoints wait for the drive and are not made up for one by one.

Whether one is due is worked out from the last runs and the clock each time BackSync looks: at the start, at least once an hour, when a place comes back, after each run, and when the task or a pause changes. So nothing has to be remembered while the drive is away, and a restart loses nothing.

A checkpoint that lacks files is a finished one (R-CHK-001.C7), so the next is due a whole period later. When the last one bears a date more than a day ahead, because the clock was wrong then, it does not count and one is saved now. The day of a monthly task can move to an earlier one for good: after 31 January comes 28 February, and after that 28 March.

The task is `automatic` with `repeat` set (M-TSK-1); without `repeat` it is on request. A task that was made before checkpoints could be repeated stays on request until the user changes it.

**Rationale.** Three checkpoints of the same day are worth no more than one.

Each try is a full copy, so a full drive or a loose cable must not start one after the other (C5). A failure needs somebody's help, so once a day is enough; one that was cut off, by the user as well, by the end of BackSync or by a drive that was pulled out, has a good chance the next time.

A checkpoint without its large files would count as finished, and no later run would add them. So a low battery never makes one that lacks files: it waits as a whole, or is finished once it has begun (C6).

**Verification.** Core tests with a fake clock, and tests of the store and the presentation. That a drive which comes back starts one has to be looked at on Windows.

| | Statement |
|---|---|
| C1 | A-RUN-1 MUST save a checkpoint when the user asks and its places are present. |
| C2 | For a repeating task, A-RUN-1 MUST save one when a week, a month or three months have passed since the last finished one and both places are present. |
| C3 | A-RUN-1 MUST save one checkpoint, not several, when more than one period has passed. |
| C4 | A-RUN-1 MUST save a checkpoint that is due by itself only after the waiting and running "same" and backup runs that involve its original have ended. |
| C5 | A-RUN-1 MUST count the time from the date that the last finished checkpoint bears, at the same local time of the day, in a shorter month on its last day; a checkpoint that failed MUST be tried again by itself a day later at the earliest, and one that was cut off or stopped an hour later at the earliest. |
| C6 | While copies of more than 100 MB are put off to save power (R-RUN-001.C6), A-RUN-1 MUST put off a checkpoint that is due by itself and holds such a file as a whole, before anything of it is written, and start it when copies are no longer put off. |
| C7 | A changed file MUST NOT start a checkpoint, and a pause of the task or of everything MUST hold back one that is due by itself. |
| V1 | A laptop switched off for three months saves one checkpoint on return. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.27 | 2026-12-27 | as built (#24): checkpoints repeat every week, month or three months; pace after a failure, low battery, reminder |
| 0.4.26 | 2026-12-27 | as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.26 | 2026-12-27 | as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
