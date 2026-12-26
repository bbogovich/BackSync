---
title: "Requirements: Live backup"
spec_version: 0.2.0
status: draft
updated: 2026-12-25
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
| C2 | No component MUST change, rename or remove a file of a backup's original; writing the marker folder is the only exception. |
| C3 | A-CORE-1 MUST plan to copy each file that is missing from the destination or differs from the original there. |
| C4 | A-CORE-1 MUST plan to remove each file from the destination that the original does not have. |
| C5 | A-CORE-1 MUST restore from the original each file that was changed in the destination, and MUST NOT raise a question about it. |
| C6 | The destination MUST hold ordinary files and folders with the original's names, sizes and modified times. |
| C7 | On the first run into a folder that holds files, A-CORE-1 MUST keep those with equal contents, and MUST raise a question that names the number of files to be replaced or removed, whatever their number. |
| C8 | A backup MUST work between any two kinds of place, without a copy on the computer. |
| V1 | A comparison of the original before and after 1,000 random backup runs finds no difference except the marker folder. |

---

### R-BAK-002 — Several destinations

**Requires:** R-BAK-001, R-PLC-002

**Requirement.** Each drive has its own memory, date and patience.

**Rationale.** Usually only one drive is connected. With a shared memory, the second drive would be believed to have what only the first received.

**Verification.** Core tests with two fake drives.

| | Statement |
|---|---|
| C1 | A-STORE-1 MUST keep a separate baseline, last success and reminder time for each destination. |
| C2 | A-RUN-1 MUST run each present destination, and MUST NOT let an absent or failed one hold up the others. |
| C3 | A destination that returns MUST be brought to the present state of the original, whatever was missed. |
| C4 | Adding a destination MUST NOT change the state of the others. |
| C5 | remindDays MUST start at 7, and at 45 when the drive is marked as kept somewhere else. |
| V1 | Two destinations updated on alternate days each end equal to the original. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.2.0 | 2026-12-25 | Page created |
