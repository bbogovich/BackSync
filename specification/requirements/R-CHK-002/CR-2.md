---
id: R-CHK-002.CR-2
target: R-CHK-002
kind: revision
version: 0.4.27
date: 2026-12-27
issue: "#24"
summary: "as built (#24): checkpoints repeat every week, month or three months; pace after a failure, low battery, reminder"
from: f9f9ca5d0f59
to: 3a0120a4e412
---

## Clauses

(none)

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -4,3 +4,3 @@
 
-A checkpoint that lacks files is a finished one (R-CHK-001.C7), so the next is due a whole period later. When the last one bears a date more than a day ahead, because the clock was wrong then, it does not count and one is saved now. Two checkpoints of a month can move to an earlier day: after 31 January comes 28 February, and after that 28 March.
+A checkpoint that lacks files is a finished one (R-CHK-001.C7), so the next is due a whole period later. When the last one bears a date more than a day ahead, because the clock was wrong then, it does not count and one is saved now. The day of a monthly task can move to an earlier one for good: after 31 January comes 28 February, and after that 28 March.
 
```
