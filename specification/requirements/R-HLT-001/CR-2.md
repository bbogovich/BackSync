---
id: R-HLT-001.CR-2
target: R-HLT-001
kind: revision
version: 0.4.26
date: 2026-12-27
issue: "#23"
summary: "as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed"
from: b2a9a5c877d7
to: b75614b4120a
---

## Clauses

@ C3 edit
~ A link MUST be late when its last success, or its creation when there was none, is longer ago than remindDays, and in trouble at twice that [-time.-]{+time; the link of a checkpoint that is saved only on request has no remindDays and is never late.+}

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -6,2 +6,4 @@
 
+Nobody is reminded of a checkpoint that is saved only on request: DLG-SETUP-03.S1 asks for no reminder time.
+
 A run that hangs looks like work, so it does not hide the age of the last success (C8). A folder on a network may never answer; the clock counts all the same (C9).
```
