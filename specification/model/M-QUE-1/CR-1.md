---
id: M-QUE-1.CR-1
target: M-QUE-1
kind: correction
version: 0.4.10
date: 2026-12-26
issue: "#10"
summary: "as built (#10): how a drive is recognised, set up, replaced and asked about"
from: 7ff86bdf4c21
to: edac08a5ea30
---

## Clauses

@ I2 insert after I1
+ A question of kind unsureDrive MUST be worked out from the drives that are connected, and not stored

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -1 +1,4 @@
 Something that waits for the user.
+
+A question about a drive has no meaning once the drive is unplugged, so it is worked out at each look. Two connected
+drives with the same marker are one question of this kind; unplugging one of them answers it.
```
