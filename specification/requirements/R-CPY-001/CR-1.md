---
id: R-CPY-001.CR-1
target: R-CPY-001
kind: correction
version: 0.4.6
date: 2026-12-26
issue: "#6"
summary: "as built (#6): retry times, room for a run, the names and records of set-aside files, putting an earlier version back, and the states of Home for skipped files and too little room"
from: 232b6956892e
to: abc167c6147d
---

## Clauses

@ C4 edit
~ A-COPY-1 MUST skip a file that another program has open for writing, with the reason "in use", and MUST try again [-after -]1, 5 and 15 minutes {+after the end of the run that found it, +}and at each later run.
@ C6 edit
~ A-COPY-1 MUST delete leftover `.backsync-part` files [-of-]{+in+} [-its-]{+the+} [-own-]{+destination, and none in an original,+} at the start of a run.
@ C8 insert after C7
+ A run whose plan needs more room at any moment than C7 allows MUST NOT copy anything, and MUST name the missing amount.
@ C9 insert after C8
+ A file for which the room no longer suffices during a run MUST be skipped, with the reason "no room".

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -6,2 +6,3 @@
 
-Given a destination that fails after n bytes, for several n, then the earlier version is still in place under the real name, and after the next run no `.backsync-part` file is left.
+Given a destination that fails after n bytes, for several n, then the earlier version is still in place under the real name, and after the next run no `.backsync-part` file is left in the destination.
+Given a file named like a leftover in the original, then a run does not touch it.
--- a/TC-3.md
+++ b/TC-3.md
@@ -3,3 +3,3 @@
 title: Files in use, and room
-verifies: [C4, C5, C7]
+verifies: [C4, C5, C7, C8, C9]
 ---
@@ -8 +8,2 @@
 Given a drive with too little room, then the run does not start and names the missing amount.
+Given room that runs out during a run, then the files that no longer fit are skipped with "no room", and those copied before are complete.
--- a/prose.md
+++ b/prose.md
@@ -1,2 +1,6 @@
-**Requirement.** Write beside, check, then rename. "Compare with what was written" means that the bytes are counted and fingerprinted on their way; reading the drive again is the job of the check in R-HLT-003.
+**Requirement.** Write beside, check, then rename. "Compare with what was written" means that the bytes are counted and fingerprinted on their way; reading the drive again is the job of the check in R-HLT-003. The program asks Windows to write the copy through to the drive before it is renamed.
+
+The original is closed as soon as its last byte is read, before the copy is flushed, so a slow drive keeps nobody from saving it. A time of C4 that passes while another run is going on is made up for right after that run; a run the user asks for starts the three times anew. The room a run needs is the most it takes at any moment: an earlier version still counts while its new one is written, and afterwards too if it is set aside (R-CPY-002).
+
+A power cut between setting the earlier version aside and the rename leaves the real name empty for the moment. The earlier version is then among the set-aside files, and the next run copies the file again.
 
```
