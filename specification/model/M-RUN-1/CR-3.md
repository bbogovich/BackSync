---
id: M-RUN-1.CR-3
target: M-RUN-1
kind: revision
version: 0.4.30
date: 2026-12-27
issue: "#27"
summary: "as built (#27): the history, its entries, the names it keeps and what is never deleted"
from: 99dfb226cea2
to: fa4e2c4cc3ca
---

## Clauses

@ F7 edit
~ removed: integer — [-counted-]{+kept+} [-by-]{+in+} [-a-]{+the+} [-run,-]{+entry+} [-not-]{+of+} [-stored-]{+the+} [-yet-]{+history (M-HIS-1.F9) only+}
@ R2 delete
- items: → M-RIT-1 (0..*)

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -2,2 +2,2 @@
 
-The store keeps the other numbers of a run but not the files removed (F7), nor its items (R2). The history (R-HLT-002, issue #27) needs both.
+The status, the reminders and the dates of checkpoints follow from it. What the run did to each file is in the history (M-HIS-1), which is apart from it and goes after 90 days.
```
