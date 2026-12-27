---
id: M-RUN-1.CR-2
target: M-RUN-1
kind: correction
version: 0.4.24
date: 2026-12-27
issue: "#35"
summary: "audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded"
from: 6aa9cd793336
to: 99dfb226cea2
---

## Clauses

@ F7 replace
- removed: integer
+ removed: integer — counted by a run, not stored yet

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -1 +1,3 @@
 One pass over one link.
+
+The store keeps the other numbers of a run but not the files removed (F7), nor its items (R2). The history (R-HLT-002, issue #27) needs both.
```
