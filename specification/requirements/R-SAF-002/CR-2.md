---
id: R-SAF-002.CR-2
target: R-SAF-002
kind: clarification
version: 0.4.19
date: 2026-12-26
issue: "#18"
summary: "as built (#18): test cases for waiting files, answers for each drive, and an incomplete put back"
from: 8aeaf5881e51
to: 69d96592dc9f
---

## Clauses

(none)

## Files

```diff
--- /dev/null
+++ b/TC-4.md
@@ -0,0 +1,9 @@
+---
+id: TC-4
+title: Waiting and answers
+verifies: [C9, C10, C11]
+---
+
+Given a run that is held for 30 of 100 files, when 25 of them are put back by hand, then the other 5 are still held, also after 2 hours and after a restart.
+Given two drives and an original that was emptied, then each is held, also the one that comes back later; "proceed" for one empties that one alone, and the next large change is asked about again.
+Given a backup of 100 files in which 30 were changed by hand, then they are restored without a question; given 30 files that only the backup has, then the run is held.
--- /dev/null
+++ b/TC-5.md
@@ -0,0 +1,9 @@
+---
+id: TC-5
+title: Put back, interrupted or incomplete
+verifies: [C7, C12, C13]
+---
+
+Given a "putBack" that ends before any of its changes, then each file is still complete on one side, the next run is held for the rest, and a second "putBack" finishes it.
+Given a file that is in use, a drive that is full, a folder in the way or a file that changed since the question, then that file is left, the others are put back, and the user is told how many are missing and the name of one.
+Given 19 files that a run of the last hour had removed, then the question says that "Put them back" does not undo that.
```
