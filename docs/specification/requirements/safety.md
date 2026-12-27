---
title: "Requirements: Conflicts and guards"
spec_version: 0.4.25
status: draft
updated: 2026-12-27
page_id: REQ.SAF
---

# Requirements: Conflicts and guards

### R-SAF-001 — Two versions of a file

**Requires:** R-SYN-001, R-CPY-002

**Requirement.** The file waits, everything else goes on, and the answer counts only for the versions the user saw.

"The state" of a version is its size and its time, and whether it is there; of a folder, the size of all in it and the
latest time. A question is also asked again when one side went back to what it was before.

**Rationale.** Rare, but the one case where the app could destroy work by being clever.

**Verification.** Core tests; view-model tests for the dialog.

| | Statement |
|---|---|
| C1 | While a question about a file is open, no component MUST change that file on either side. |
| C2 | A-CORE-1 MUST go on with all other files. |
| C3 | A-STORE-1 MUST keep open questions over a restart. |
| C4 | On an answer, A-CORE-1 MUST put the chosen version on both sides and set the other aside; for "both", it MUST name the second side's version as in R-SYN-002.C7 and copy both; for "delete", it MUST set aside the one that is left. What an answer sets aside MUST be kept for at least 30 days. |
| C5 | When a side has changed since the question was shown, A-CORE-1 MUST NOT carry out the answer, and MUST ask again with the new state. This holds for A-UI-1 when it takes the answer, and for A-CORE-1 when it carries it out. |
| C6 | A-CORE-1 MUST keep an answer given while a side is away, and carry it out when both are present, subject to C5. |
| C7 | A-CORE-1 MUST withdraw a question when both sides have become equal. |
| C8 | A-UI-1 MUST NOT mark either version as recommended. |
| C9 | "Both" MUST NOT be offered or carried out when one side holds a folder or nothing at the path. |
| C10 | When a folder that is not kept holds something that was skipped or left out, A-CORE-1 MUST NOT remove it, MUST report the path as skipped, and MUST keep the answer. |
| V1 | No sequence of runs without an answer changes either version. |

---

### R-SAF-002 — Holding a large change

**Requires:** R-SYN-003, R-BAK-001

**Requirement.** Both limits must be reached: 20 files *and* a quarter of the folder. A side that has become empty is always held, however small the folder: one file is enough. A backup that is empty while the original is full is filled again without a question, because nothing is lost.

Where the first wording left a case open, the reading that asks was built: a question stays until each of its files is back (C9), an answer counts for one drive and one run (C10), and files that only the backup has count as removed (C11). The share is taken of the files that both sides have now. That number shrinks while files disappear, so a slow loss is held a little earlier than a quarter of the first number.

**Rationale.** An encrypting virus or a failing disk changes files in many small steps, so an hour is looked at together. "Put them back" is the only case in which a backup's original is written to, and only because the user asked for it. The versions that were there are set aside in the original, in its own hidden folder, and expire there like those of the backup.

The look of C8 only reads. When the change is gone, the question is withdrawn, and the next run does the rest.

**Built so far.** The engine holds, goes ahead and puts back for a backup and for two folders that are kept the same, in both directions. The app offers both kinds of task, and the question, the look of C8 and the answer reach the user for both.

**Verification.** Core tests at and around the limits, store tests with several drives, a restart and a drive that comes back, and tests of the texts. The dialog itself was compiled, not opened.

| | Statement |
|---|---|
| C1 | A-CORE-1 MUST hold a run when it would remove or replace, on one side, at least 20 files that are at least 25% of the files in the baseline; the two sides are counted apart, and one side that is held holds the whole run. |
| C2 | A-CORE-1 MUST hold a run that would remove or replace at least one file because the other side holds no file any more; folders that are left there do not count as files. |
| C3 | A-CORE-1 MUST add up removals and replacements over all runs of the last hour for C1, each path once; what a first match (R-BAK-001.C7) or an answer to this question covered is not counted again. |
| C4 | A held run MUST change nothing on either side. |
| C5 | A-UI-1 MUST show the numbers, the folders concerned and the folder in which the change arose. |
| C6 | On "proceed", A-CORE-1 MUST plan again and go ahead when the files that were not in the question, or have changed since, are no more than 10% of those that were, and ask again otherwise; it also asks again when the side has become empty since. |
| C7 | On "putBack", A-CORE-1 MUST copy the removed and replaced files from the other side to where the change arose, setting present versions aside; a file that has changed on either side since the question is left as it is and reported. |
| C8 | While a run is held, A-RUN-1 MUST look every hour whether the change is still there, and withdraw the question when it is not; this look MUST NOT change a file, and a folder that is away leaves the question as it is. |
| C9 | A file that a question named MUST NOT be removed or replaced without an answer until it is back, also when fewer files than in C1 are left, when more than an hour has passed, after a restart of BackSync and after a "putBack" that did not finish; a file that cannot be seen because its folder is skipped goes on waiting. |
| C10 | An answer MUST cover only the destination it was given for. It is used once, for the next run that reaches its end; it is not stored, so after a restart of BackSync the question is asked again. |
| C11 | In a backup, files that only the backup has MUST count as removed for C1, and files that were changed only in the backup MUST NOT count (R-BAK-001.C5). |
| C12 | "putBack" MUST copy only the files of the question. Files that runs of the last hour had already removed or replaced stay in the set-aside files, and A-UI-1 MUST say how many they are. |
| C13 | A "putBack" that is stopped, or cannot put back a file, MUST keep what it has put back, and A-UI-1 MUST name how many files are missing and one of them. |
| V1 | Deleting 500 files one by one within an hour is held after a part of them. |

---

### R-SAF-003 — Folder pairs that cannot work

**Requires:** R-PLC-001

**Requirement.** Pairs that would copy into themselves or fight over a folder are refused with a reason.

**Rationale.** The same folder may be known as `N:\Docs` and as `\\nas\docs`; the marker shows that it is one.

A backup makes its destination like its original, so anything else that is written there would be removed again. That
is so whichever of the two tasks was there first (C2, C6). Two checkpoints may share a folder. The other task is named
in the reason.

A circle can also be closed by backups, or by a folder inside another one (C7). A chain is no circle: A–B and B–C are
accepted.

The folder that is suggested instead of a whole drive has the name of the task, or "BackSync" when Windows does not allow
that name (C5). The original may be a whole drive.

**Limit.** Folders are told to be one by their drive, their network address or their marker. Two folders without a
marker, reached under addresses that Windows does not connect, such as the name and the IP address of a NAS, look like
two. Once one of them has its marker, a second check notices it.

**Verification.** Core tests with tables of arrangements, on drives and a NAS that exist only in memory, and a test with
the real store that a refused destination stays as it was. Real drives, a real NAS and links were not tried.

| | Statement |
|---|---|
| C1 | A-PLACE-1 MUST refuse a task whose folders are the same or one inside the other, also when they are reached under different addresses. |
| C2 | A-PLACE-1 MUST refuse a folder as a backup's destination when another task writes to it, to a folder in it or to a folder above it. |
| C3 | A-PLACE-1 MUST refuse a "same" task that would connect two folders that other "same" tasks already connect. |
| C4 | A-PLACE-1 MUST allow the destination of one "same" task to be the original of a backup or a checkpoint. |
| C5 | A-PLACE-1 MUST refuse the whole of a drive or network share as a destination, and suggest a folder on it. |
| C6 | A-PLACE-1 MUST refuse any task that would write to a folder a backup writes to, to a folder in it or to a folder above it. |
| C7 | A-PLACE-1 MUST refuse a task when a change could come back through other tasks, of any kind and also through folders inside one another, to the folder where it was made. |
| C8 | A refused folder MUST be left as it was: nothing is written to it, and its drive is not set up. |
| V1 | No accepted set of tasks makes a change travel in a circle. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.25 | 2026-12-27 | as built (#43): what an answer or 'Put them back' sets aside keeps its own days, 30 at least, and the texts say so |
| 0.4.24 | 2026-12-27 | audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded |
| 0.4.20 | 2026-12-26 | as built (#19): questions about files are stored, shown and answered, and an answer counts only for the versions shown |
| 0.4.19 | 2026-12-26 | as built (#18): test cases for waiting files, answers for each drive, and an incomplete put back |
| 0.4.18 | 2026-12-26 | as built (#18): unusually large changes are held, answered for each drive, and can be put back |
| 0.4.15 | 2026-12-26 | as built (#15): order of tasks, circles of any kind, and a refused folder stays as it was |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.24 | 2026-12-27 | audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded |
| 0.4.20 | 2026-12-26 | as built (#19): questions about files are stored, shown and answered, and an answer counts only for the versions shown |
| 0.4.19 | 2026-12-26 | as built (#18): test cases for waiting files, answers for each drive, and an incomplete put back |
| 0.4.18 | 2026-12-26 | as built (#18): unusually large changes are held, answered for each drive, and can be put back |
| 0.4.15 | 2026-12-26 | as built (#15): order of tasks, circles of any kind, and a refused folder stays as it was |
| 0.2.0 | 2026-12-25 | Page created |
