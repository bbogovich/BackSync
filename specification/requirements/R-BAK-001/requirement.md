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
