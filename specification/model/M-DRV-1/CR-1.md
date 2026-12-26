---
id: M-DRV-1.CR-1
target: M-DRV-1
kind: correction
version: 0.4.10
date: 2026-12-26
issue: "#10"
summary: "as built (#10): how a drive is recognised, set up, replaced and asked about"
from: 08b0a35e88c8
to: 073b55227f66
---

## Clauses

@ F11 insert after F10
+ leftAlone: list — marker and serial numbers of connected drives that the user said are not this one

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -1 +1,3 @@
 The marker is the file `.backsync-drive/drive.json` in the drive's root.
+
+What was left alone is remembered with the known drive that it resembled, so that the question is not asked again.
```
