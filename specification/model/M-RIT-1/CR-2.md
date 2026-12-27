---
id: M-RIT-1.CR-2
target: M-RIT-1
kind: revision
version: 0.4.30
date: 2026-12-27
issue: "#27"
summary: "as built (#27): the history, its entries, the names it keeps and what is never deleted"
from: 4cd3b70ed6bb
to: 9d83bd5d5510
---

## Clauses

@ meta.title
- Run item
+ File of an entry
@ F4 edit
~ side: enum{+ · optional+} — source or destination, the side that was [-written-]{+written; empty when nothing was+}
@ R1 insert after F4
+ entry: → M-HIS-1 (1)

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -2,2 +2,3 @@
 
-Not stored yet: the store has no table for run items. It comes with the history (R-HLT-002, issue #27).
+A file that was changed is noted in the same step as the baseline (M-FIL-1), so that neither is there without the other. A file that was left as it is by run
+after run is stored once, with the first and the last of these entries.
```
