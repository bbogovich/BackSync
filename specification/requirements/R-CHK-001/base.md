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
<!-- file: TC-1.md -->
---
id: TC-1
title: Two checkpoints
verifies: [C1, C2, C4, C5]
---

Given 100 files and a checkpoint, when 3 are changed and a second one is saved, then both folders hold 100 files each, 3 new files were written, all are read-only, and each list holds 100 fingerprints.
<!-- file: TC-2.md -->
---
id: TC-2
title: Links that cannot be made
verifies: [C3]
---

Given a stored file with 1,000 links, or a destination without links, then the file is copied and the checkpoint is complete.
<!-- file: TC-3.md -->
---
id: TC-3
title: Interruption and room
verifies: [C6, C7, C9]
---

Given a drive removed after 40 of 100 files, then the checkpoint is not offered for restoring, and is complete or gone after the drive returns.
Given a file in use, then the checkpoint finishes and names it as skipped.
Given too little room, then nothing is written.
<!-- file: TC-4.md -->
---
id: TC-4
title: Never touched again
verifies: [C8]
---

Given three finished checkpoints, when all other operations run for 60 days of fake time, then their fingerprints are unchanged and none is missing.
<!-- file: prose.md -->
**Requirement.** A checkpoint is a dated folder with everything in it. Files that did not change are stored once and appear in several checkpoints.

**Rationale.** The user can open any checkpoint in File Explorer, even years later on another computer. Marking files read-only protects shared ones from being edited by accident.

**Verification.** Core tests on real temporary folders, because links need a real file system.
