---
id: R-RUN-001.CR-5
target: R-RUN-001
kind: clarification
version: 0.4.36
date: 2026-12-27
issue: "#44"
summary: TC-2 names its tests (#44); no clause and no behaviour changes
from: 7079eecd19fe
to: 0a80aa6b523d
---

## Clauses

(none)

## Files

```diff
--- a/TC-2.md
+++ b/TC-2.md
@@ -8,2 +8,2 @@
 
-No automated test yet: issue #44.
+Tests: `SyncRunTests.OnlyTheLargeCopyIsPutOff`, `FileQuestionTests.BothVersionsWaitWhileOneOfThemIsPutOff`, `SchedulerTests.OnlyLargeCopiesAndALowBatteryCount`.
```
