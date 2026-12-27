---
id: R-CHK-001
title: Saving a checkpoint
status: active
version: 0.4.26
rev: 2
page: REQ.CHK
slot: reqs
order: 10
source: [F-CHK-1.C1, F-CHK-1.C3, F-CHK-1.C4, F-CHK-1.AC1, F-CHK-1.AC2, F-CHK-1.AC3, F-CHK-1.AC4, F-CHK-1.AC5]
constrained_by: [A-CHK-1, M-CHK-1, ADR-5]
design: [SCR-TASK-01.E6, DLG-SETUP-05.S1]
requires: [R-CPY-001, R-CPY-003]
hash: 71f4275b8fb2
refs: [A-CHK-1, A-UI-1]
pins: [specification@0.4.24]
---

C1: A-CHK-1 MUST write a checkpoint to `BackSync Checkpoints/<task name>/<yyyy-MM-dd HHmm>/` in the destination, with all files under their own names and paths; the task name is changed where Windows does not allow it for a folder, and a second one in the same minute gets " (2)".
C2: A-CHK-1 MUST copy every file into each checkpoint, and MUST NOT share stored files between checkpoints.
C3: A-UI-1 MUST show how much room one checkpoint needs before the task is created.
C4: A-CHK-1 MUST mark the files of a checkpoint as read-only.
C5: A-CHK-1 MUST write the checkpoint's list, with the SHA-256 of each file, and set finished as the last step.
C6: A-CHK-1 MUST remove an unfinished checkpoint of its own task when its drive is next present, at the latest within an hour or at the next run, and MUST NOT list it or offer it for restoring; it removes only the files that the list names, and nothing in a folder without a readable list.
C7: A-CHK-1 MUST record a file that changed while it was being copied or was in use as skipped, and list it; the checkpoint is finished without it and says how many files it lacks, and the file is not tried again until the next checkpoint. A run that could copy no file, or during which the drive became full, leaves no checkpoint.
C8: No component MUST change or delete a finished checkpoint, except when the user deletes it.
C9: A-CHK-1 MUST compare the needed room with the free room before it starts, and MUST NOT start when it does not fit.
V1: After changing every original file, all fingerprints of an earlier checkpoint are unchanged.
