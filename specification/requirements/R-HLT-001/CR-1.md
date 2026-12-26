---
id: R-HLT-001.CR-1
target: R-HLT-001
kind: revision
version: 0.4.9
date: 2026-12-26
issue: "#9"
summary: "as built (#9): the status is worked out from stored facts and the clock, also during a run and after a restart; a late backup is named and notified"
from: c52aa683f918
to: b2a9a5c877d7
---

## Clauses

@ meta.design
- [ST-1, SCR-HOME-01.E1, SCR-HOME-01.E3, SCR-HOME-01.S2, SCR-HOME-01.S4, SCR-TASK-01.E1, SCR-TASK-01.E5]
+ [ST-1, SCR-HOME-01.E1, SCR-HOME-01.E3, SCR-HOME-01.S2, SCR-HOME-01.S4, SCR-HOME-01.S12, SCR-HOME-02.E3, SCR-TASK-01.E1, SCR-TASK-01.E5]
@ C8 insert after C7
+ A run that is going on MUST NOT hide that its link is late, in trouble or without a backup.
@ C9 insert after C8
+ A-HLT-1 MUST go on working out the status while looking for a place does not come to an end.
@ C10 insert after C9
+ The time of the last notification MUST be stored, so that a restart does not repeat it within a day.
@ C11 insert after C10
+ A link whose facts cannot be read, or whose run ended with an unexpected error, MUST be shown as a problem.

## Files

```diff
--- /dev/null
+++ b/TC-4.md
@@ -0,0 +1,10 @@
+---
+id: TC-4
+title: What must not hide the age
+verifies: [C8, C9, C10, C11]
+---
+
+Given a link that is late, when a run starts, then it is still late and the progress is shown beside it; when the run ends as a success, then it is up to date.
+Given a look for the folders that never ends, then the status still turns to late by the clock.
+Given a notification and a restart within a day, then there is no second one; after a day there is.
+Given facts that cannot be read, or a run that ends with an unexpected error, then the status is "Problem".
--- a/prose.md
+++ b/prose.md
@@ -6,2 +6,4 @@
 
-**Verification.** Core tests with a fake clock.
+A run that hangs looks like work, so it does not hide the age of the last success (C8). A folder on a network may never answer; the clock counts all the same (C9).
+
+**Verification.** Tests of the core, the store and the presentation with a fake clock. That Windows shows the notification has to be looked at.
```
