---
id: R-CPY-003.CR-2
target: R-CPY-003
kind: correction
version: 0.4.14
date: 2026-12-26
issue: "#14"
summary: "as built (#14): what is already at the destination keeps its name, skipped paths are never taken for deleted, and names and sizes have their own sentence"
from: 079474f709e7
to: 8469f89a9464
---

## Clauses

@ meta.design
- [DLG-SETUP-02.S1, DLG-SETUP-02.S3, SCR-TASK-01.E5]
+ [DLG-SETUP-02.S1, DLG-SETUP-02.S3, SCR-HOME-01.S10, SCR-TASK-01.E5]
@ C6 insert after C5
+ A new folder whose name the destination does not allow MUST be skipped with all that is in it.
@ C7 insert after C6
+ A path skipped for its name or size MUST NOT be taken for deleted, in this run or a later one; an earlier version at the destination MUST stay.
@ C8 insert after C7
+ What the destination holds already MUST keep its spelling there when it is replaced or something is copied into it, and its name MUST NOT be a reason to skip it.
@ C9 insert after C8
+ Two names in one folder that are the same in Unicode form C, apart from upper and lower case, MUST both be left alone and reported.
@ C10 insert after C9
+ A destination whose format is not known, and an original that is away at setup, MUST NOT prevent the task; C5 then applies.
@ C11 insert after C10
+ A destination that cannot hold the largest file MUST be refused before anything is written to it.

## Files

```diff
--- /dev/null
+++ b/TC-3.md
@@ -0,0 +1,10 @@
+---
+id: TC-3
+title: What is there already
+verifies: [C6, C7, C8, C9]
+---
+
+Given a new folder "a:b" with files, then none of them is copied, the rest is, and a second run neither copies nor removes anything of it, in a backup and in a two-way sync.
+Given a file at the destination whose new version is too large, then the earlier version stays, also after a second run.
+Given a folder that the destination spells in the other Unicode form, when a file in it changes and another is added, then both go into that folder.
+Given both Unicode forms of a name in one folder, then neither is touched and both are reported.
--- /dev/null
+++ b/TC-4.md
@@ -0,0 +1,8 @@
+---
+id: TC-4
+title: Setup without an answer
+verifies: [C10, C11]
+---
+
+Given a drive whose format Windows does not say and a file of 5 GB, then the destination is accepted.
+Given a FAT32 drive and a file of 5 GB, then the drive is refused and no marker is on it.
--- a/prose.md
+++ b/prose.md
@@ -4,2 +4,8 @@
 
-**Verification.** Core tests with fake destinations of each format.
+Names are judged by the rules of Windows wherever the destination is, because BackSync runs on Windows. The reason tells characters, invisible characters, names that Windows keeps for itself, such as "aux", and a space or full stop at the end apart. FAT and FAT32 are the formats with a limit.
+
+A name that is at the destination already is evidently possible there (C8). A format that is not known is no limit (C10), because a copy that fails is reported, while a drive refused wrongly could never be used.
+
+A change of only upper or lower case is not carried over (R-BAK-001.C6), and neither is one of only the Unicode form.
+
+**Verification.** Tests of the planners and the engine with made-up places that follow the rules of Windows, and of the refusal at setup with the real store and a made-up format. No drive was formatted for them, and what a NAS answers is not known yet.
```
