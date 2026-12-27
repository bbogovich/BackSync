---
id: R-RST-002.CR-1
target: R-RST-002
kind: revision
version: 0.4.29
date: 2026-12-27
issue: "#26"
summary: "as built (#26): damaged files are put nowhere, live backups are checked against the drive, ticks, undo, another computer's drive, and marks for the tasks"
from: 3dde604aa5e4
to: acb69ec9ac29
---

## Clauses

@ C8 insert after C7
+ A-CHK-1 MUST NOT put a file in place when it differs from the checkpoint's list; the present file stays.
@ C9 insert after C8
+ A-CHK-1 MUST check each file restored from a live backup, which has no list, against the file on the drive.
@ C10 insert after C9
+ A-CHK-1 MUST only read a drive that this computer does not know.
@ C11 insert after C10
+ A-CHK-1 MUST leave a present file that is in use or cannot be set aside, and name it.

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -3,3 +3,3 @@
 title: Back and undone
-verifies: [C1, C2, C3]
+verifies: [C1, C2, C3, C8, C11, V1]
 ---
@@ -7,2 +7,4 @@
 Given a changed and a deleted file, when both are put back, then they equal the checkpoint and are not read-only, and the changed version is set aside, also with keepDays 0.
-Given a damaged file in the checkpoint, then it is named.
+Given a damaged file in the checkpoint, then it is named, it is put nowhere, and the present file is unchanged.
+Given a present file that is in use, or changed after the comparison, then the first is left and named, and the second is set aside as it is now.
+Given a restore of changed and deleted files, when it is undone, then the folder is as it was, without the files and folders the restore made.
--- a/TC-2.md
+++ b/TC-2.md
@@ -3,3 +3,3 @@
 title: Elsewhere, and other sources
-verifies: [C4, C5, C6]
+verifies: [C4, C5, C6, C9, C10]
 ---
@@ -7,3 +7,4 @@
 Given a folder that already holds Notes.txt, then the restored one is "Notes 2.txt".
-Given an empty local store and a drive with a checkpoint and a live backup, then both can be listed and restored.
+Given an empty local store and a drive with a checkpoint and a live backup, then both can be listed and restored, and the drive has the same files as before.
+Given a file of the live backup that changes while it is read, then it is not put in place.
 Given set-aside files on two places, then they are in one list, newest first.
--- a/TC-3.md
+++ b/TC-3.md
@@ -7 +7,3 @@
 Given a folder that is kept the same as another, when a deleted file is put back, then the next run copies it to the other side and does not remove it.
+Given a folder with a backup, when a file is put back that has the size and time of the last run, then the next run copies it.
+Given so many replaced files that a task will ask before it carries them on, then the restore says so and stays, and the task asks.
--- a/prose.md
+++ b/prose.md
@@ -4,2 +4,5 @@
 
+**A damaged file is not put back**, not even under another name: C3 asks that it is named, and only leaving the present file
+loses nothing. Another checkpoint may have it undamaged. The user can still copy the damaged one in File Explorer.
+
 **Verification.** Core tests, and a manual test on a second computer.
```
