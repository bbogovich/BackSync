---
id: R-PLC-002.CR-1
target: R-PLC-002
kind: clarification
version: 0.4.0
date: 2026-12-25
issue: "#33"
summary: NAS by network path; every order of attachment tested (#33)
from: 2234bfce09b1
to: e438fa581747
---

## Clauses

(none)

## Files

```diff
--- a/TC-2.md
+++ b/TC-2.md
@@ -8 +8,2 @@
 Given two connected drives with the same driveId, then neither is present and one question is open.
+Given three known exFAT drives attached in each of the six possible orders, with letters given out in order of attachment, then every drive is recognised as itself and each task writes to the drive it was set up with.
```
