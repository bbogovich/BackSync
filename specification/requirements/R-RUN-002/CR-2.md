---
id: R-RUN-002.CR-2
target: R-RUN-002
kind: revision
version: 0.4.35
date: 2026-12-27
issue: "#45"
summary: "as built (#45): a test case for the rest of a run on request while a place is away"
from: b3e1115001a2
to: 4c8ddc201081
---

## Clauses

(none)

## Files

```diff
--- /dev/null
+++ b/TC-7.md
@@ -0,0 +1,13 @@
+---
+id: TC-7
+title: The rest of a run while a place is away
+verifies: [C1, C6, C10, C11]
+---
+
+Given a link on request that is to run again for files that were in use, and its place is away as that falls due, then nothing runs, and nothing is looked for all the time, also not for days; when the place is back, then it runs once, after the 2 seconds of C11 and within 10 seconds.
+Given a place that comes and goes, then the link runs once, and not before the place stays for 2 seconds.
+Given a pause as well, then it runs once, after the pause has ended and the place is back, in either order.
+Given a run that finds the place away before anybody noticed, or a drive that Windows did not let go after all, then the link still runs once; on a drive that was let go it runs only when the drive has come back.
+Given a link on request with nothing left to do again, a run by the user meanwhile, or a removed task, then nothing runs by itself when the place is back.
+Given an automatic link, or a task that became automatic meanwhile, then it runs once, not twice.
+Tests: `SchedulerTests.Retries.cs`.
```
