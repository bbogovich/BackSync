---
id: R-SYN-002.CR-1
target: R-SYN-002
kind: correction
version: 0.4.17
date: 2026-12-26
issue: "#17"
summary: "as built (#17): what the answer covers, when a first match asks and when it is completed, files against folders, and 30 days for what it replaces"
from: 151f547e65cc
to: 1b68e763a800
---

## Clauses

@ C7 edit
~ With "both", A-CORE-1 MUST give the second side's version a name like "Budget (from NAS).xlsx", with the place's own name, and add a number when that name is [-taken.-]{+taken; characters that Windows does not allow in a file name become hyphens.+}
@ C10 insert after C9
+ When both sides hold files, a skipped path counting as one, A-CORE-1 MUST change nothing before there is an answer; when one side holds none, it needs no answer.
@ C11 insert after C10
+ A-CORE-1 MUST apply the choice only to the versions that were counted (C4), and MUST leave a differing file that is new or changed since then as a question.
@ C12 insert after C11
+ A-CORE-1 MUST count a first match as completed when every step was tried, also when files were skipped or are in question.
@ C13 insert after C12
+ When a first match was stopped, was cut off or lacked room, A-CORE-1 MUST start it again without using the baseline it had recorded.
@ C14 insert after C13
+ A-CORE-1 MUST leave a path that is a file on one side and a folder on the other as a question, with every choice.

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -3,3 +3,3 @@
 title: Counting
-verifies: [C2, C3, C4]
+verifies: [C2, C3, C4, C10]
 ---
@@ -7 +7,3 @@
 Given 3 equal files with different dates, 2 only on the first side, 1 only on the second and 2 that differ, then the counts are 3, 2, 1 and 2, and only files of equal size with different times were read.
+Given files on both sides and no answer, then nothing is changed; given files on one side only, then they are copied without a question.
+Given a folder that could not be read on one side, then nothing in it is counted, copied or removed, and later runs do not take its files for deleted.
--- a/TC-2.md
+++ b/TC-2.md
@@ -3,3 +3,3 @@
 title: Choices
-verifies: [C1, C5, C6, C7, C8]
+verifies: [C1, C5, C6, C7, C8, C11, C12, C14]
 ---
@@ -9 +9,4 @@
 Given that "Budget (from NAS).xlsx" exists, then "both" makes "Budget (from NAS) 2.xlsx".
+Given a differing file that is new or changed after the counting, then it is a question and stays as it is.
+Given a file on one side that is a folder on the other, then it is a question with every choice.
+Given too little room for a second version, or a copy that fails while both are kept, then both versions are still there.
--- a/TC-3.md
+++ b/TC-3.md
@@ -3,3 +3,3 @@
 title: Lost memory
-verifies: [C9]
+verifies: [C1, C9, C13, V1]
 ---
@@ -7 +7,3 @@
 Given a completed link whose baseline is deleted, when a run is due, then a first match is needed and nothing is removed.
+Given a completed link whose folder is chosen anew, then its baseline is empty.
+Given a first match that is stopped, or cut off before any of its changes, for each choice, when it is run again, then it is completed, nothing was removed and every version still exists.
--- a/prose.md
+++ b/prose.md
@@ -6,2 +6,6 @@
 
-**Verification.** Core tests with small trees for each choice.
+The answer is about the versions the user saw. What changed after the comparison was not part of it, so it becomes a question.
+
+What the choice replaces is kept for at least 30 days, whatever the task keeps otherwise (R-CPY-002), because the dialog promises it (DLG-SETUP-04.E3).
+
+**Verification.** Core tests with small trees for each choice, with random trees, and with a run that is cut off before each change.
```
