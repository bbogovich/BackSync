---
id: R-HLT-001.CR-4
target: R-HLT-001
kind: revision
version: 0.4.27
date: 2026-12-27
issue: "#24"
summary: "as built (#24): checkpoints repeat every week, month or three months; pace after a failure, low battery, reminder"
from: a6fc4d65c187
to: dd7b2cc400f0
---

## Clauses

(none)

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -8,3 +8,3 @@
 
-A checkpoint that keeps failing is tried again each day (R-CHK-002.C5). The user is told beside the clock when it begins to fail, and not again until one has been saved in between or BackSync has been started again without a stored failure; the card keeps saying it, and the reminder of C6 comes in addition once it is late.
+A checkpoint that keeps failing is tried again each day (R-CHK-002.C5). The user is told beside the clock when it begins to fail, and not again until one has been saved in between; the card keeps saying it, and the reminder of C6 comes in addition once it is late.
 
```
