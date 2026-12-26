---
id: R-SAF-003.CR-1
target: R-SAF-003
kind: revision
version: 0.4.15
date: 2026-12-26
issue: "#15"
summary: "as built (#15): order of tasks, circles of any kind, and a refused folder stays as it was"
from: 2ea22c58eeca
to: af4f18ba8ea8
---

## Clauses

@ C6 insert after C5
+ A-PLACE-1 MUST refuse any task that would write to a folder a backup writes to, to a folder in it or to a folder above it.
@ C7 insert after C6
+ A-PLACE-1 MUST refuse a task when a change could come back through other tasks, of any kind and also through folders inside one another, to the folder where it was made.
@ C8 insert after C7
+ A refused folder MUST be left as it was: nothing is written to it, and its drive is not set up.

## Files

```diff
--- /dev/null
+++ b/TC-2.md
@@ -0,0 +1,8 @@
+---
+id: TC-2
+title: Order and circles
+verifies: [C6, C7]
+---
+
+Given a backup into a folder, then a two-way sync or a checkpoint that would write to it is refused, and so is a backup into the folder of an earlier checkpoint; two checkpoints into one folder are accepted.
+Given tasks of any kind that lead from A to B, then one that leads back to A is refused, also when only a folder in A or B is concerned; a chain that does not come back is accepted.
--- /dev/null
+++ b/TC-3.md
@@ -0,0 +1,9 @@
+---
+id: TC-3
+title: One folder under several addresses
+verifies: [C1, C2]
+---
+
+Given a folder on the NAS that a backup uses, when it, a folder in it or one above it is chosen through a letter whose address Windows does not name, then the marker shows it and it is refused.
+Given an original and a destination that are one folder under two such addresses, then the check refuses them once the original has its marker.
+Given a drive that has another letter than before, then a folder on it that a backup uses is refused.
--- /dev/null
+++ b/TC-4.md
@@ -0,0 +1,8 @@
+---
+id: TC-4
+title: A folder instead of the whole
+verifies: [C5]
+---
+
+Given the root of a drive or of a share, by address or by letter, then a folder on it with the task's name is suggested, or "BackSync" when Windows does not allow the name.
+Given a letter that leads to a folder of a share, then it is not taken for the whole share.
--- /dev/null
+++ b/TC-5.md
@@ -0,0 +1,7 @@
+---
+id: TC-5
+title: A refused destination stays as it was
+verifies: [C1, C2, C5, C8]
+---
+
+Given a stored backup, when a destination is added that is inside its original or another destination, or is a whole drive, then it is refused, has no marker, and the task is unchanged.
--- a/prose.md
+++ b/prose.md
@@ -4,2 +4,17 @@
 
-**Verification.** Core tests with a table of arrangements.
+A backup makes its destination like its original, so anything else that is written there would be removed again. That
+is so whichever of the two tasks was there first (C2, C6). Two checkpoints may share a folder. The other task is named
+in the reason.
+
+A circle can also be closed by backups, or by a folder inside another one (C7). A chain is no circle: A–B and B–C are
+accepted.
+
+The folder that is suggested instead of a whole drive has the name of the task, or "BackSync" when Windows does not allow
+that name (C5). The original may be a whole drive.
+
+**Limit.** Folders are told to be one by their drive, their network address or their marker. Two folders without a
+marker, reached under addresses that Windows does not connect, such as the name and the IP address of a NAS, look like
+two. Once one of them has its marker, a second check notices it.
+
+**Verification.** Core tests with tables of arrangements, on drives and a NAS that exist only in memory, and a test with
+the real store that a refused destination stays as it was. Real drives, a real NAS and links were not tried.
```
