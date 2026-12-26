---
id: R-CHK-001.CR-1
target: R-CHK-001
kind: revision
version: 0.3.0
date: 2026-12-25
issue: "#32"
summary: "SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32)"
from: 81b71af9ceb6
to: 567d05f04ec7
---

## Clauses

@ C2 replace
- Where hard links are supported, A-CHK-1 MUST link each file whose path, size and time equal those in the last finished checkpoint to the file stored there, and copy all others.
+ A-CHK-1 MUST copy every file into each checkpoint, and MUST NOT share stored files between checkpoints.
@ C3 replace
- A-CHK-1 MUST copy a file afresh when its stored file already has 1,000 links, or when linking fails.
+ A-UI-1 MUST show how much room one checkpoint needs before the task is created.

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -6,2 +6,2 @@
 
-Given 100 files and a checkpoint, when 3 are changed and a second one is saved, then both folders hold 100 files each, 3 new files were written, all are read-only, and each list holds 100 fingerprints.
+Given 100 files and a checkpoint, when 3 are changed and a second one is saved, then both folders hold 100 files each, 100 files were written for the second one, all are read-only, and each list holds 100 fingerprints.
--- a/TC-2.md
+++ b/TC-2.md
@@ -2,3 +2,3 @@
 id: TC-2
-title: Links that cannot be made
+title: Room for one checkpoint
 verifies: [C3]
@@ -6,2 +6,2 @@
 
-Given a stored file with 1,000 links, or a destination without links, then the file is copied and the checkpoint is complete.
+Given a folder of 2 GB and a new checkpoint task, then the summary names 2 GB for each checkpoint before "Start" can be clicked.
--- a/prose.md
+++ b/prose.md
@@ -1,5 +1,7 @@
-**Requirement.** A checkpoint is a dated folder with everything in it. Files that did not change are stored once and appear in several checkpoints.
+**Requirement.** A checkpoint is a dated folder with everything in it. Every checkpoint is a full copy.
 
-**Rationale.** The user can open any checkpoint in File Explorer, even years later on another computer. Marking files read-only protects shared ones from being edited by accident.
+**Rationale.** The user can open any checkpoint in File Explorer, even years later on another computer. Marking files read-only protects them from being edited by accident.
 
-**Verification.** Core tests on real temporary folders, because links need a real file system.
+The drives are exFAT, which has no hard links, and the folders hold a couple of GB (SRC-2). Twelve monthly checkpoints of 2 GB are 24 GB.
+
+**Verification.** Core tests on real temporary folders, because read-only marks need a real file system.
```
