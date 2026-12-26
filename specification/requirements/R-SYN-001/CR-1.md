---
id: R-SYN-001.CR-1
target: R-SYN-001
kind: correction
version: 0.4.7
date: 2026-12-26
issue: "#7"
summary: "as built (#7): what keeps a folder, names that differ only in case, a file missing after a run was cut off, and files that became online-only"
from: 598cba90a49d
to: 00834deeee19
---

## Clauses

@ C8 edit
~ A-CORE-1 MUST plan the removal of a folder only when it is in the baseline, is gone from the other side and holds nothing that stays.{+ A new or changed file, a file in question, a skipped path and a file that is left out by its name (R-SCN-001.C3) all stay.+}
@ C9 edit
~ A-CORE-1 MUST treat paths that differ only in upper and lower case as the same path, and MUST report two such files {+or folders +}on one side as [-skipped.-]{+skipped, with nothing in them planned.+}

## Files

```diff
--- a/TC-4.md
+++ b/TC-4.md
@@ -7,3 +7,4 @@
 Given a folder deleted on one side in which the other side has a new file, then the folder and the new file stay and the rest is removed.
+Given a folder deleted on one side in which the other side has a file in question, a link or a Thumbs.db, then the folder stays.
 Given a file replaced by a folder of the same name, then there is a question.
-Given Notes.txt and notes.txt on a side that allows both, then both are reported as skipped and nothing is changed.
+Given Notes.txt and notes.txt on a side that allows both, then both are reported as skipped and nothing is changed; the same for two folders, whatever is in them.
--- a/prose.md
+++ b/prose.md
@@ -4,2 +4,4 @@
 
+A folder that was deleted on one side stays on the other as long as something in it stays, also a file that BackSync leaves out, such as Thumbs.db.
+
 **Rationale.** With a baseline, "new here" and "deleted there" are different things. Times are only compared with earlier times from the same side, so a wrong clock does no harm. Two seconds allow for file systems that store times coarsely.
```
