---
title: "Requirements: Live backup"
spec_version: 0.4.18
status: draft
updated: 2026-12-26
page_id: REQ.BAK
---

# Requirements: Live backup

### R-BAK-001 — Planning a live backup

**Requires:** R-SYN-003, R-CPY-002

**Requirement.** One direction only. The backup equals the original after each run; the original is only read.

Restoring with "Put them back" (R-SAF-002) is a separate action that the user starts. It is not part of a backup run.

**Rationale.** A backup in ordinary files is useful even without BackSync.

**Verification.** Core tests; the random test also watches every write to the original's side.

| | Statement |
|---|---|
| C1 | A-CORE-1 MUST plan actions of a backup only for the destination. |
| C2 | No component MUST change, rename or remove a file of a backup's original; writing the marker folder is the only exception, besides "Put them back" (R-SAF-002.C7), which the user asks for, and the expiry of what it set aside there. |
| C3 | A-CORE-1 MUST plan to copy each file that is missing from the destination or differs from the original there. |
| C4 | A-CORE-1 MUST plan to remove each file and folder from the destination that the original does not have, except what C10 leaves alone. |
| C5 | A-CORE-1 MUST restore from the original each file that was changed in the destination, and MUST NOT raise a question about it. |
| C6 | The destination MUST hold ordinary files and folders with the original's names, sizes and modified times, within 2 seconds; a change of only upper or lower case in a name is not carried over, and the time of the chosen folder itself is not set. |
| C7 | On the first run into a folder that holds files, A-CORE-1 MUST keep those with equal contents, and MUST raise a question that names the number of files to be replaced or removed, whatever their number; when that number is 0 it asks nothing. Before the answer nothing in the destination is changed. |
| C8 | A backup MUST work between any two kinds of place, without a copy on the computer. |
| C9 | The answer to C7 MUST cover only the files it was asked about, with the size and time they had then; when the run finds another file to replace or remove, it asks again. The answer is not stored: after a restart of BackSync the question is asked again, until a run has matched the two folders. |
| C10 | Nothing MUST be changed or removed in the destination at or below a path that was skipped or left out on either side (R-SCN-001), or that has two names on one side that differ only in case; the folders above it stay. |
| C11 | When a path is a file on one side and a folder on the other, A-CORE-1 MUST clear the one in the destination first and then copy the original; a folder that has to stay (C10) is reported as skipped instead. |
| C12 | A-CORE-1 MUST look at a path again on both sides directly before each action on it, and MUST leave it to the next run when it differs from the scan or has become online-only. |
| C13 | A-CORE-1 MUST set the times of folders last; one that cannot be set MUST NOT count as a failure, and is tried again by the next run. |
| V1 | A comparison of the original before and after 1,000 random backup runs finds no difference except the marker folder. |

---

### R-BAK-002 — Several destinations

**Requires:** R-BAK-001, R-PLC-002

**Requirement.** Each drive has its own memory, date and patience.

**Rationale.** Usually only one drive is connected. With a shared memory, the second drive would be believed to have what only the first received.

One after the other (C6), because all read the same original. The cost is that a slow drive makes the next one wait.

What happens in one drive happens in each of them, but not without a question when it is unusually much (R-SAF-002): an original that was emptied is held for every drive that was matched, the present ones in this run, an absent one in the first run after it is back. Each drive has its own question, and the answer for one does not count for another.

**Verification.** Tests with the real store and engine, where folders stand for the drives, and tests of the state of Home with two drives. Real drives are not part of them.

| | Statement |
|---|---|
| C1 | A-STORE-1 MUST keep a separate baseline, last success and reminder time for each destination. |
| C2 | A-RUN-1 MUST run each present destination, and MUST NOT let an absent or failed one hold up the others. |
| C3 | A destination that returns MUST be brought to the present state of the original, whatever was missed. |
| C4 | Adding a destination MUST NOT change the state of the others. |
| C5 | remindDays MUST start at 7, and at 45 when the drive is marked as kept somewhere else. |
| C6 | The present destinations of a task MUST be updated one after the other, and none further once the user stops the run. |
| C7 | Each destination MUST have its own first run (R-BAK-001.C9); the answer for one MUST NOT count for another. |
| C8 | A folder that the task already has, as its original or as a destination, MUST be refused as a new destination. |
| V1 | Two destinations updated on alternate days each end equal to the original. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.18 | 2026-12-26 | as built (#18): unusually large changes are held, answered for each drive, and can be put back |
| 0.4.13 | 2026-12-26 | as built (#13): destinations run one after the other, and each has its own first run, status, sentence and button |
| 0.4.8 | 2026-12-26 | as built (#8): the first-run answer, conflicts, what stays, folder times, and the state on Home |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.13 | 2026-12-26 | as built (#13): destinations run one after the other, and each has its own first run, status, sentence and button |
| 0.4.8 | 2026-12-26 | as built (#8): the first-run answer, conflicts, what stays, folder times, and the state on Home |
| 0.2.0 | 2026-12-25 | Page created |
