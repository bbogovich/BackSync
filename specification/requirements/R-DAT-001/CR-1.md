---
id: R-DAT-001.CR-1
target: R-DAT-001
kind: revision
version: 0.4.33
date: 2026-12-27
issue: "#30"
summary: "as built (#30): files to leave out and what happens when the list changes, the copy of the settings on each backup drive, loading it on a new computer, about and report"
from: 640b358fb10a
to: 42e58ec44382
---

## Clauses

@ meta.design
- [SCR-SET-01.E5, SCR-SET-01.S1]
+ [SCR-SET-01.E5, SCR-SET-01.E6, SCR-SET-01.S1, DLG-SET-01, DLG-SET-02]
@ C4 replace
- A-STORE-1 MUST write a copy of tasks and places, without file lists or history, to `.backsync-drive` of each backup drive after each change to them.
+ A-STORE-1 MUST write a copy of tasks, places and the settings for new tasks and names to leave out, without file lists, history or sign-ins, to `.backsync-drive` of each drive that holds a backup, within a minute after each change to them or after the drive comes back; as a whole or not at all, never to a drive that is not recognised or is being let go, and a copy that fails MUST NOT end a run.
@ C5 edit
~ "Load from a drive" MUST bring in those tasks paused, and ask for each folder that is not [-found.-]{+found by its own marker; it MUST NOT open an address on the network before the user has chosen "Load".+}
@ C6 edit
~ Tasks brought in from a drive MUST{+ NOT take over any baseline: they+} begin with a first match, and a backup among them MUST NOT {+replace or +}remove files before the user has continued [-it.-]{+it and answered what its first run asks. Files that were set aside there MUST NOT be deleted before the task has run here.+}
@ C9 insert after C8
+ Each computer MUST have its own file `settings-<computer id>.json` on the drive, and MUST NOT write over that of another computer or of a newer version.
@ C10 insert after C9
+ A copy that is read MUST be checked as a whole before anything is stored; one that is damaged, too large, of a newer version, or whose paths lead elsewhere MUST NOT be loaded, and the user MUST be told which drive it is on.
@ C11 insert after C10
+ Loading MUST NOT change a task that has run on this computer. A task from another computer MUST get an identity of its own, the same each time, so that neither computer takes the unfinished checkpoints and set-aside files of the other for its own.
@ C12 insert after C11
+ The settings for new tasks and the names to leave out MUST be taken over only when this computer has no tasks; otherwise the user is told which names differ.
@ C13 insert after C12
+ The report for someone who helps MUST NOT contain names of files, folders, tasks, computers or drives; the user MUST see it before it is saved, and A-UI-1 MUST NOT send it.

## Files

```diff
--- a/TC-2.md
+++ b/TC-2.md
@@ -7 +7,4 @@
 Given a drive from another computer, then its tasks appear paused; one whose folder is missing asks for it; and a backup with an empty original removes nothing.
+Given a loaded backup whose original is empty or has other files, then its first run asks, and until the answer the drive is as it was.
+Given a drive that is being let go, that is not recognised or that cannot be written, then no copy is written and nothing else stops.
+Given a folder on the network in the copy, then it is not opened before "Load".
--- /dev/null
+++ b/TC-4.md
@@ -0,0 +1,9 @@
+---
+id: TC-4
+title: Two computers and one drive
+verifies: [C9, C11, C12]
+---
+
+Given two computers that back up to one drive, then each has its own file there and neither changes that of the other.
+Given the same copy loaded twice, then each task is there once, and a task that has run is as it was.
+Given a computer that has tasks, then its days and names to leave out stay, and the names that differ are said.
--- /dev/null
+++ b/TC-5.md
@@ -0,0 +1,7 @@
+---
+id: TC-5
+title: A copy that cannot be trusted
+verifies: [C10]
+---
+
+Given a copy that is cut off, too large, of a newer version, with a path that has "..", with a task without folders or with absurd numbers, then nothing is stored, and the user is told on which drive it is.
--- /dev/null
+++ b/TC-6.md
@@ -0,0 +1,7 @@
+---
+id: TC-6
+title: A report without names
+verifies: [C13]
+---
+
+Given tasks, folders, drives and own names to leave out with telling names, then none of them is in the report, and what is saved is what was shown.
--- /dev/null
+++ b/TC-M2.md
@@ -0,0 +1,7 @@
+---
+id: TC-M2
+title: A new computer in Windows
+verifies: [C4, C5, C6]
+---
+
+Take a backup drive to a second Windows computer with BackSync. Load the settings, show one folder that is somewhere else, and continue a backup whose original is empty. The drive keeps its files until the question is answered.
--- a/prose.md
+++ b/prose.md
@@ -2,4 +2,6 @@
 
-**Rationale.** When the laptop is lost, the drive alone must be enough to go on. A new, empty laptop must not be mistaken for a folder whose files were deleted, so tasks arrive paused.
+**Rationale.** When the laptop is lost, the drive alone must be enough to go on. A new, empty laptop must not be mistaken for a folder whose files were deleted, so tasks arrive paused and know nothing of what their folders held.
 
-**Verification.** Core tests that end the process at random moments.
+The names of tasks, folders, drives and the computer can be read by whoever has the drive, as the files of the backup can; the settings say so. When the other computer stays in use, both write to the same folder on the drive. BackSync cannot see that from here, so the user is told to stop its tasks first. The checkpoints of the other computer can be brought back as before, but no task here counts or deletes them.
+
+**Verification.** Core tests that end the process at random moments. Store tests that load the copy of one computer on another, with real folders.
```
