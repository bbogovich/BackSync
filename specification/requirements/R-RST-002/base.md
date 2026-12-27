---
id: R-RST-002
title: Putting files back
status: active
version: 0.2.0
rev: 0
page: REQ.RST
slot: reqs
order: 40
source: [F-RST-1.C2, F-RST-1.C3, F-RST-1.AC3, F-RST-1.AC4, F-SAF-3.AC1]
constrained_by: [A-CHK-1, A-COPY-1]
design: [SCR-REST-01.E5, SCR-REST-01.E6, SCR-REST-01.S4, SCR-REST-01.S5, SCR-REST-01.S6]
requires: [R-RST-001, R-CPY-002]
hash: 3dde604aa5e4
pins: [specification@0.4.24]
---

C1: A-CHK-1 MUST copy chosen files to their old paths, make missing folders, and clear the read-only mark.
C2: A-CHK-1 MUST set aside a present file before it is replaced, for at least 30 days, even when the task keeps nothing.
C3: A-CHK-1 MUST compare the fingerprint of each restored file with the checkpoint's list, and name each file that differs.
C4: A-CHK-1 MUST restore into any folder the user picks, without replacing files there, by adding a number to a name that is taken.
C5: A-CHK-1 MUST list and restore checkpoints and live backups found on a drive that this computer does not know.
C6: A-CHK-1 MUST list set-aside files of all present places, newest first, with the days left, and bring them back.
C7: A restored file MUST count as a new change for every task that involves its folder.
V1: Restoring and then undoing the restore leaves the folder as it was.
<!-- file: TC-1.md -->
---
id: TC-1
title: Back and undone
verifies: [C1, C2, C3]
---

Given a changed and a deleted file, when both are put back, then they equal the checkpoint and are not read-only, and the changed version is set aside, also with keepDays 0.
Given a damaged file in the checkpoint, then it is named.
<!-- file: TC-2.md -->
---
id: TC-2
title: Elsewhere, and other sources
verifies: [C4, C5, C6]
---

Given a folder that already holds Notes.txt, then the restored one is "Notes 2.txt".
Given an empty local store and a drive with a checkpoint and a live backup, then both can be listed and restored.
Given set-aside files on two places, then they are in one list, newest first.
<!-- file: TC-3.md -->
---
id: TC-3
title: Passing it on
verifies: [C7]
---

Given a folder that is kept the same as another, when a deleted file is put back, then the next run copies it to the other side and does not remove it.
<!-- file: prose.md -->
**Requirement.** Restoring is itself harmless: what it replaces is set aside, and the checkpoint is only read.

**Rationale.** People restore under stress and sometimes choose the wrong date.

**Verification.** Core tests, and a manual test on a second computer.
