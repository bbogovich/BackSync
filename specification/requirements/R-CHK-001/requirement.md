---
id: R-CHK-001
title: Saving a checkpoint
status: active
version: 0.2.0
rev: 0
page: REQ.CHK
slot: reqs
order: 10
source: [F-CHK-1.C1, F-CHK-1.C3, F-CHK-1.C4, F-CHK-1.AC1, F-CHK-1.AC2, F-CHK-1.AC3, F-CHK-1.AC4, F-CHK-1.AC5]
constrained_by: [A-CHK-1, M-CHK-1, ADR-5]
design: [SCR-TASK-01.E6, DLG-SETUP-05.S1]
requires: [R-CPY-001, R-CPY-003]
hash: 81b71af9ceb6
---

C1: A-CHK-1 MUST write a checkpoint to `BackSync Checkpoints/<task name>/<yyyy-MM-dd HHmm>/` in the destination, with all files under their own names and paths.
C2: Where hard links are supported, A-CHK-1 MUST link each file whose path, size and time equal those in the last finished checkpoint to the file stored there, and copy all others.
C3: A-CHK-1 MUST copy a file afresh when its stored file already has 1,000 links, or when linking fails.
C4: A-CHK-1 MUST mark the files of a checkpoint as read-only.
C5: A-CHK-1 MUST write the checkpoint's list, with the SHA-256 of each file, and set finished as the last step.
C6: A-CHK-1 MUST complete or remove an unfinished checkpoint when its drive is next present, and MUST NOT offer it for restoring.
C7: A-CHK-1 MUST record a file that changed while it was being copied or was in use as skipped, and list it.
C8: No component MUST change or delete a finished checkpoint, except when the user deletes it.
C9: A-CHK-1 MUST compare the needed room with the free room before it starts, and MUST NOT start when it does not fit.
V1: After changing every original file, all fingerprints of an earlier checkpoint are unchanged.
