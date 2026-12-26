---
id: UC-SETUP-03.CR-1
target: UC-SETUP-03
kind: revision
version: 0.2.0
date: 2026-12-25
issue: "#32"
summary: "SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32)"
pins: [definition@0.2.0]
from: 8e595825da8a
to: c7701187daac
---

## Clauses

@ X1 edit
~ S2 — the drive [-cannot-]{+has+} [-share-]{+too+} [-unchanged-]{+little+} [-files-]{+room+} [-between-]{+for+} [-checkpoints-]{+one checkpoint+} → the [-user-]{+missing amount+} is [-told-]{+shown+} [-that-]{+and+} [-each-]{+Next+} [-checkpoint-]{+stays+} [-needs the full space-]{+off+}

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -1 +1 @@
-The first checkpoint takes as long as copying the folder. Later ones are much quicker on a drive formatted as NTFS.
+The first checkpoint takes as long as copying the folder. So does each later one, because every checkpoint is complete by itself.
```
