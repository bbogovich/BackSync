---
id: R-SYN-003.CR-1
target: R-SYN-003
kind: correction
version: 0.4.7
date: 2026-12-26
issue: "#7"
summary: "as built (#7): what keeps a folder, names that differ only in case, a file missing after a run was cut off, and files that became online-only"
from: d8ec036bbf5f
to: 8b05f3b16a95
---

## Clauses

@ C1 edit
~ A-CORE-1 MUST check directly before each action that both files still have the size and time of the [-scan,-]{+scan and that neither has become online-only,+} and MUST leave the path to the next run otherwise.
@ C7 insert after C6
+ When a run ended after an earlier version was set aside and before the new one had its name (R-CPY-001.C1), the next run MUST copy the file again and MUST NOT treat it as deleted.

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -3,5 +3,5 @@
 title: Ending after every step
-verifies: [C2, C5, C6]
+verifies: [C2, C5, C6, C7]
 ---
 
-For a plan with copies, replacements, removals and folders, end the run after step 1, 2, … n, start again, and compare: the final state is always the same.
+For a plan with copies, replacements, removals and folders, end the run after step 1, 2, … n, start again, and compare: the final state is always the same. The steps include the one between setting an earlier version aside and naming the new one; the file is then copied, with no question and no removal.
--- a/TC-2.md
+++ b/TC-2.md
@@ -7 +7,2 @@
 Given a file that is edited between scan and copy, then it is not touched in this run and is handled in the next.
+Given a file that becomes online-only between scan and copy, then it is not read.
--- a/prose.md
+++ b/prose.md
@@ -1,2 +1,4 @@
 **Requirement.** A run is a series of small steps that are each complete in themselves. It can end anywhere.
+
+Between setting an earlier version aside and naming the new one, a file is missing for a moment. If the run ends there, the unfinished copy that is left beside it tells the next run that nobody deleted the file.
 
```
