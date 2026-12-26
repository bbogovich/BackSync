---
id: R-HLT-003.CR-1
target: R-HLT-003
kind: revision
version: 0.3.0
date: 2026-12-25
issue: "#32"
summary: "SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32)"
from: 339f864ceb36
to: 0c9ec1514b08
---

## Clauses

@ C2 replace
- A stored file shared by several checkpoints MUST be read once.
+ A-HLT-1 MUST show its progress in files and bytes, and the date of the last complete check.

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -6,3 +6,3 @@
 
-Given one changed byte, one missing file and one shared file in 3 checkpoints, then the first two are reported, and the shared one was read once.
+Given one changed byte and one missing file in 3 checkpoints, then both are reported with the checkpoint they belong to, the progress reaches the full number of files, and the drive shows today as its last check.
 Given a backed-up file without a stored fingerprint, then it is compared with the original and its fingerprint is stored.
```
