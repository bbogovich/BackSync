---
id: ST-1.CR-1
target: ST-1
kind: revision
version: 0.3.7
date: 2026-12-26
issue: "#9"
summary: "as built (#9): the status is worked out from stored facts and the clock, also during a run and after a restart; a late backup is named and notified"
pins: [definition@0.4.0]
from: 0141e10b65da
to: b1a49d01b237
---

## Clauses

@ S6 edit
~ "Problem" (red, cross): the last run could not [-finish,-]{+finish+} or{+ was stopped,+} the last success is older than twice the reminder [-time-]{+time, or the status cannot be worked out+}
@ S7 edit
~ "No backup yet" (amber, triangle): {+no run of +}the task has [-never-]{+ever finished; one that+} finished{+ with skipped files counts as finished+}
@ S9 edit
~ "Up to date except 3 [-files"-]{+items"+} (amber, triangle): finished, but files {+or folders +}were skipped
@ T6 edit
~ S5 → [-S2-]{+S1+} — the place is back and a run [-starts-]{+has finished with nothing skipped; while it is going on the task stays late (V2)+}
@ T9 insert after V1
+ S7 → S1 — the first run finishes and nothing was skipped
@ T10 insert after T9
+ S2 → S6 — the run cannot finish, or is stopped
@ V2 insert after T10
+ the order of V1 also holds while a run is going on, so that a run that hangs cannot hide that the task is late; the progress is then shown beside the status. Only S4 gives way to a run, because the run asks again
@ V3 insert after V2
+ the status is worked out from what is stored and the clock, so it is the same after a restart

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -1 +1,3 @@
-These nine phrases are the only status words in the app. The overall status, on the icon beside the clock and at the top of Home, is the most serious status of any task.
+These nine phrases are the only status words in the app. The overall status, on the icon beside the clock and at the top of Home, is the most serious status of any task that is not paused.
+
+A task that is late or in trouble keeps that word while it is being updated. It turns green when the run has finished, not when it starts.
```
