---
id: R-BAK-002.CR-1
target: R-BAK-002
kind: correction
version: 0.4.13
date: 2026-12-26
issue: "#13"
summary: "as built (#13): destinations run one after the other, and each has its own first run, status, sentence and button"
from: 675342f404f8
to: 226d6e5e73de
---

## Clauses

@ meta.design
- [DLG-SETUP-02.E3, DLG-SETUP-03.E3, SCR-TASK-01.E2, SCR-TASK-01.E7]
+ [DLG-SETUP-02.E3, DLG-SETUP-03.E3, SCR-HOME-01.E2, SCR-HOME-01.E3, SCR-TASK-01.E2, SCR-TASK-01.E7]
@ C6 insert after C5
+ The present destinations of a task MUST be updated one after the other, and none further once the user stops the run.
@ C7 insert after C6
+ Each destination MUST have its own first run (R-BAK-001.C9); the answer for one MUST NOT count for another.
@ C8 insert after C7
+ A folder that the task already has, as its original or as a destination, MUST be refused as a new destination.

## Files

```diff
--- /dev/null
+++ b/TC-3.md
@@ -0,0 +1,9 @@
+---
+id: TC-3
+title: Each drive for itself
+verifies: [C2, C6, C7, C8]
+---
+
+Given two connected drives, when the run to the first fails or that drive is unplugged, then the second is still updated; when the user stops the run, then the second is not started.
+Given two drives that both hold a file the original lacks, when the question is answered for one, then only that one is updated and the other asks again.
+Given a task with two drives, when its original or one of its destinations is added again, then it is refused and the task stays as it was.
--- a/prose.md
+++ b/prose.md
@@ -4,2 +4,6 @@
 
-**Verification.** Core tests with two fake drives.
+One after the other (C6), because all read the same original. The cost is that a slow drive makes the next one wait.
+
+What happens in one drive happens in each of them. While nothing holds back large removals (R-SAF-002), an original that was emptied empties every drive that was matched, each into its own set-aside files: the present ones in this run, an absent one in the first run after it is back.
+
+**Verification.** Tests with the real store and engine, where folders stand for the drives, and tests of the state of Home with two drives. Real drives are not part of them.
```
