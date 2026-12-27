---
id: R-SAF-001.CR-1
target: R-SAF-001
kind: revision
version: 0.4.20
date: 2026-12-26
issue: "#19"
summary: "as built (#19): questions about files are stored, shown and answered, and an answer counts only for the versions shown"
from: b2dfb38b21e6
to: d77325eec248
---

## Clauses

@ C4 edit
~ On an answer, A-CORE-1 MUST put the chosen version on both sides and set the other aside; for "both", it MUST name the second side's version as in R-SYN-002.C7 and copy [-both.-]{+both; for "delete", it MUST set aside the one that is left. What an answer sets aside MUST be kept for at least 30 days.+}
@ C5 edit
~ When a side has changed since the question was shown, A-CORE-1 MUST NOT carry out the answer, and MUST ask again with the new state.{+ This holds for A-UI-1 when it takes the answer, and for A-CORE-1 when it carries it out.+}
@ C9 insert after C8
+ "Both" MUST NOT be offered or carried out when one side holds a folder or nothing at the path.
@ C10 insert after C9
+ When a folder that is not kept holds something that was skipped or left out, A-CORE-1 MUST NOT remove it, MUST report the path as skipped, and MUST keep the answer.

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -8 +8,2 @@
 When the user makes both equal by hand, then the question is gone.
+Runs with random changes and random answers change a file in question only by an answer to the versions shown (V1).
--- a/TC-2.md
+++ b/TC-2.md
@@ -3,3 +3,3 @@
 title: Answers
-verifies: [C4, C5, C6]
+verifies: [C4, C5, C6, C9, C10]
 ---
@@ -9 +9,4 @@
 Given an answer while the NAS is away, then it is carried out on its return.
+Given a file on one side and a folder on the other, then "both" is refused, and the one that is not chosen is set aside.
+Given a folder with an item that could not be read, then the folder stays, the path is reported, and the answer is carried out by a later run.
+An answer that is cut off after any step loses no version.
--- a/TC-3.md
+++ b/TC-3.md
@@ -6,2 +6,2 @@
 
-The dialog's model gives both versions the same emphasis, and no button is the default.
+The dialog's model gives both versions the same emphasis, no button is the default, and the focus starts on the file name.
--- a/prose.md
+++ b/prose.md
@@ -1,2 +1,5 @@
 **Requirement.** The file waits, everything else goes on, and the answer counts only for the versions the user saw.
+
+"The state" of a version is its size and its time, and whether it is there; of a folder, the size of all in it and the
+latest time. A question is also asked again when one side went back to what it was before.
 
```
