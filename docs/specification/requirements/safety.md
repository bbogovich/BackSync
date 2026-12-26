---
title: "Requirements: Conflicts and guards"
spec_version: 0.4.15
status: draft
updated: 2026-12-26
page_id: REQ.SAF
---

# Requirements: Conflicts and guards

### R-SAF-001 — Two versions of a file

**Requires:** R-SYN-001, R-CPY-002

**Requirement.** The file waits, everything else goes on, and the answer counts only for the versions the user saw.

**Rationale.** Rare, but the one case where the app could destroy work by being clever.

**Verification.** Core tests; view-model tests for the dialog.

| | Statement |
|---|---|
| C1 | While a question about a file is open, no component MUST change that file on either side. |
| C2 | A-CORE-1 MUST go on with all other files. |
| C3 | A-STORE-1 MUST keep open questions over a restart. |
| C4 | On an answer, A-CORE-1 MUST put the chosen version on both sides and set the other aside; for "both", it MUST name the second side's version as in R-SYN-002.C7 and copy both. |
| C5 | When a side has changed since the question was shown, A-CORE-1 MUST NOT carry out the answer, and MUST ask again with the new state. |
| C6 | A-CORE-1 MUST keep an answer given while a side is away, and carry it out when both are present, subject to C5. |
| C7 | A-CORE-1 MUST withdraw a question when both sides have become equal. |
| C8 | A-UI-1 MUST NOT mark either version as recommended. |
| V1 | No sequence of runs without an answer changes either version. |

---

### R-SAF-002 — Holding a large change

**Requires:** R-SYN-003, R-BAK-001

**Requirement.** Both limits must be reached: 20 files *and* a quarter of the folder. An empty side is always held.

**Rationale.** An encrypting virus or a failing disk changes files in many small steps, so an hour is looked at together. "Put them back" is the only case in which a backup's original is written to, and only because the user asked for it.

**Verification.** Core tests at and around the limits.

| | Statement |
|---|---|
| C1 | A-CORE-1 MUST hold a run when it would remove or replace, on one side, at least 20 files that are at least 25% of the files in the baseline. |
| C2 | A-CORE-1 MUST hold a run when one side is empty and the baseline holds at least one file. |
| C3 | A-CORE-1 MUST add up removals and replacements over all runs of the last hour for C1. |
| C4 | A held run MUST change nothing on either side. |
| C5 | A-UI-1 MUST show the numbers, the folders concerned and the side on which the change arose. |
| C6 | On "proceed", A-CORE-1 MUST plan again and go ahead when no more than 10% further files are concerned, and ask again otherwise. |
| C7 | On "putBack", A-CORE-1 MUST copy the removed and replaced files from the other side to where the change arose, setting present versions aside. |
| C8 | While a run is held, A-RUN-1 MUST look every hour whether the change is still there, and withdraw the question when it is not. |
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
| 0.4.15 | 2026-12-26 | as built (#15): order of tasks, circles of any kind, and a refused folder stays as it was |
| 0.2.0 | 2026-12-25 | Page created |
| 0.2.0 | 2026-12-25 | Page created |
