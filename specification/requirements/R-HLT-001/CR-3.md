---
id: R-HLT-001.CR-3
target: R-HLT-001
kind: revision
version: 0.4.27
date: 2026-12-27
issue: "#24"
summary: "as built (#24): checkpoints repeat every week, month or three months; pace after a failure, low battery, reminder"
from: b75614b4120a
to: a6fc4d65c187
---

## Clauses

@ C2 edit
~ A run MUST count as a success only when it followed a full scan of both sides, reached its end, and left no file skipped or in [-question.-]{+question; a finished checkpoint counts also when it lacks files.+}
@ C3 edit
~ A link MUST be late when its last success, or its creation when there was none, is longer ago than remindDays, and in trouble at twice that time; the link of a checkpoint that is saved only on request has no remindDays and is never [-late.-]{+late, and that of a repeating one has a week more than its period: 14, 38 or 99 days.+}

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -6,3 +6,5 @@
 
-Nobody is reminded of a checkpoint that is saved only on request: DLG-SETUP-03.S1 asks for no reminder time.
+Nobody is reminded of a checkpoint that is saved only on request. DLG-SETUP-03.S1 asks for no reminder time, so that of a repeating one follows from its period: there is a week to connect the drive, and longer months are not reminded too early.
+
+A checkpoint that keeps failing is tried again each day (R-CHK-002.C5). The user is told beside the clock when it begins to fail, and not again until one has been saved in between or BackSync has been started again without a stored failure; the card keeps saying it, and the reminder of C6 comes in addition once it is late.
 
```
