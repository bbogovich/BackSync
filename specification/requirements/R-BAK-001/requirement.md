---
id: R-BAK-001
title: Planning a live backup
status: active
version: 0.4.18
rev: 2
page: REQ.BAK
slot: reqs
order: 130
source: [F-BAK-1.C1, F-BAK-1.C2, F-BAK-1.C3, F-BAK-1.AC1, F-BAK-1.AC2, F-BAK-1.AC3, F-BAK-1.AC4]
constrained_by: [A-CORE-1]
design: [DLG-SETUP-01.E2, DLG-SETUP-05.E3]
requires: [R-SYN-003, R-CPY-002]
hash: 05546d69d139
refs: [A-CORE-1, R-SAF-002, R-SCN-001]
pins: [specification@0.4.24]
---

C1: A-CORE-1 MUST plan actions of a backup only for the destination.
C2: No component MUST change, rename or remove a file of a backup's original; writing the marker folder is the only exception, besides "Put them back" (R-SAF-002.C7), which the user asks for, and the expiry of what it set aside there.
C3: A-CORE-1 MUST plan to copy each file that is missing from the destination or differs from the original there.
C4: A-CORE-1 MUST plan to remove each file and folder from the destination that the original does not have, except what C10 leaves alone.
C5: A-CORE-1 MUST restore from the original each file that was changed in the destination, and MUST NOT raise a question about it.
C6: The destination MUST hold ordinary files and folders with the original's names, sizes and modified times, within 2 seconds; a change of only upper or lower case in a name is not carried over, and the time of the chosen folder itself is not set.
C7: On the first run into a folder that holds files, A-CORE-1 MUST keep those with equal contents, and MUST raise a question that names the number of files to be replaced or removed, whatever their number; when that number is 0 it asks nothing. Before the answer nothing in the destination is changed.
C8: A backup MUST work between any two kinds of place, without a copy on the computer.
C9: The answer to C7 MUST cover only the files it was asked about, with the size and time they had then; when the run finds another file to replace or remove, it asks again. The answer is not stored: after a restart of BackSync the question is asked again, until a run has matched the two folders.
C10: Nothing MUST be changed or removed in the destination at or below a path that was skipped or left out on either side (R-SCN-001), or that has two names on one side that differ only in case; the folders above it stay.
C11: When a path is a file on one side and a folder on the other, A-CORE-1 MUST clear the one in the destination first and then copy the original; a folder that has to stay (C10) is reported as skipped instead.
C12: A-CORE-1 MUST look at a path again on both sides directly before each action on it, and MUST leave it to the next run when it differs from the scan or has become online-only.
C13: A-CORE-1 MUST set the times of folders last; one that cannot be set MUST NOT count as a failure, and is tried again by the next run.
V1: A comparison of the original before and after 1,000 random backup runs finds no difference except the marker folder.
