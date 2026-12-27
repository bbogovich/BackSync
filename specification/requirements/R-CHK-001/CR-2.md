---
id: R-CHK-001.CR-2
target: R-CHK-001
kind: revision
version: 0.4.26
date: 2026-12-27
issue: "#23"
summary: "as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed"
from: 567d05f04ec7
to: 71f4275b8fb2
---

## Clauses

@ C1 edit
~ A-CHK-1 MUST write a checkpoint to `BackSync Checkpoints/<task name>/<yyyy-MM-dd HHmm>/` in the destination, with all files under their own names and [-paths.-]{+paths; the task name is changed where Windows does not allow it for a folder, and a second one in the same minute gets " (2)".+}
@ C6 replace
- A-CHK-1 MUST complete or remove an unfinished checkpoint when its drive is next present, and MUST NOT offer it for restoring.
+ A-CHK-1 MUST remove an unfinished checkpoint of its own task when its drive is next present, at the latest within an hour or at the next run, and MUST NOT list it or offer it for restoring; it removes only the files that the list names, and nothing in a folder without a readable list.
@ C7 replace
- A-CHK-1 MUST record a file that changed while it was being copied or was in use as skipped, and list it.
+ A-CHK-1 MUST record a file that changed while it was being copied or was in use as skipped, and list it; the checkpoint is finished without it and says how many files it lacks, and the file is not tried again until the next checkpoint. A run that could copy no file, or during which the drive became full, leaves no checkpoint.

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -6,2 +6,4 @@
 
+An unfinished checkpoint is removed and not completed: files may have changed since, and a checkpoint shows one moment. When its task was removed from BackSync, it stays on the drive, because removing a task deletes nothing (R-RUN-002.C12).
+
 **Verification.** Core tests on real temporary folders, because read-only marks need a real file system.
```
