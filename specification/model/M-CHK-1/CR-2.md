---
id: M-CHK-1.CR-2
target: M-CHK-1
kind: revision
version: 0.4.26
date: 2026-12-27
issue: "#23"
summary: "as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed"
from: f102735ca303
to: 22421a04c515
---

## Clauses

@ F10 insert after F9
+ taskId: guid — the task that saved it; only its own checkpoints are listed, and removed when unfinished

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -1 +1 @@
-Stored as `checkpoint.json` beside the checkpoint's folder of files.
+Stored beside the checkpoint's folder of files as `<yyyy-MM-dd HHmm>.jsonl`: the first line has the fields F1 to F6, F10 and the number of skipped files, and each further line is one file or one skipped path. It is written before the first file is copied, with the paths to come, and replaced as a whole at the end.
```
