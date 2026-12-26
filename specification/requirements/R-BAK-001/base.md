---
id: R-BAK-001
title: Planning a live backup
status: active
version: 0.2.0
rev: 0
page: REQ.BAK
slot: reqs
order: 130
source: [F-BAK-1.C1, F-BAK-1.C2, F-BAK-1.C3, F-BAK-1.AC1, F-BAK-1.AC2, F-BAK-1.AC3, F-BAK-1.AC4]
constrained_by: [A-CORE-1]
design: [DLG-SETUP-01.E2, DLG-SETUP-05.E3]
requires: [R-SYN-003, R-CPY-002]
hash: 7c29b9f2c965
---

C1: A-CORE-1 MUST plan actions of a backup only for the destination.
C2: No component MUST change, rename or remove a file of a backup's original; writing the marker folder is the only exception.
C3: A-CORE-1 MUST plan to copy each file that is missing from the destination or differs from the original there.
C4: A-CORE-1 MUST plan to remove each file from the destination that the original does not have.
C5: A-CORE-1 MUST restore from the original each file that was changed in the destination, and MUST NOT raise a question about it.
C6: The destination MUST hold ordinary files and folders with the original's names, sizes and modified times.
C7: On the first run into a folder that holds files, A-CORE-1 MUST keep those with equal contents, and MUST raise a question that names the number of files to be replaced or removed, whatever their number.
C8: A backup MUST work between any two kinds of place, without a copy on the computer.
V1: A comparison of the original before and after 1,000 random backup runs finds no difference except the marker folder.
<!-- file: TC-1.md -->
---
id: TC-1
title: Equal afterwards
verifies: [C3, C4, C5, C6]
---

Given additions, changes and removals in the original, and a changed and an extra file in the backup, then after a run both trees are equal, and the versions removed from the backup are set aside.
<!-- file: TC-2.md -->
---
id: TC-2
title: The original is only read
verifies: [C1, C2]
---

Given a file mover that records every write, then 1,000 random runs contain no write to the original's side except the marker folder.
<!-- file: TC-3.md -->
---
id: TC-3
title: A folder that is not empty, and NAS to USB
verifies: [C7, C8]
---

Given a destination with 3 files of which 1 also is in the original with equal contents, then the question names 2 files, and nothing is changed before the answer.
Given a fake NAS and a fake drive, then a run writes nothing to the computer's own file system.
<!-- file: prose.md -->
**Requirement.** One direction only. The backup equals the original after each run; the original is only read.

Restoring with "Put them back" (R-SAF-002) is a separate action that the user starts. It is not part of a backup run.

**Rationale.** A backup in ordinary files is useful even without BackSync.

**Verification.** Core tests; the random test also watches every write to the original's side.
