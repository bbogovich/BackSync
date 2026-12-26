---
id: SCR-HOME-01.CR-5
target: SCR-HOME-01
kind: revision
version: 0.3.7
date: 2026-12-26
issue: "#9"
summary: "as built (#9): the status is worked out from stored facts and the clock, also during a run and after a restart; a late backup is named and notified"
pins: [definition@0.4.0]
from: 22aa25bf79c4
to: a2543b19b471
---

## Clauses

@ E1 edit
~ Attention bar | the most serious thing that needs the user | one sentence with what to do; a click opens it; further items are counted, "and 2 [-more"-]{+more"; what S6 says and a late backup (S12) are both shown, one under the other+}
@ E3 replace
- Task status | ST-1 | icon, word and the time of the last complete check; before the first check after a start, "Not checked since BackSync started" and when the task was last up to date
+ Task status | ST-1 | icon and word; for "Up to date" and "Up to date except …" also when the last check ended, "checked at 18:38" or, when that was not today, with the date; for every other status when the task was last up to date, if it ever was; it is the same after a restart
@ E4 edit
~ Progress | the running task | files done of files to do, and the time left once it can be [-estimated-]{+estimated; when the status stays more serious than "Copying" during a run (ST-1.V2), they are on a line of their own under it+}
@ S8 edit
~ state away: a folder is [-away-]{+away, seen at the start, every hour, after sleep or+} when a [-task-]{+run+} is started[- by hand-] → the status is [-"Away",-]{+"Away" unless a more serious one applies,+} and a sentence names the folder, says that nothing [-was-]{+is+} copied{+ while it is away+} and asks to connect it or put it back
@ S12 insert after S11
+ state late: the last success, or the making of the task when there was none, is longer ago than the reminder time → the attention bar names the original, the backup and the days, and says what to do, by whether a folder is away or a run is going on
@ S13 insert after S12
+ state after a restart: the last run was skipped, held, stopped or failed before BackSync was started → the status is as before, and a sentence says what is still known and that "Update now" shows the rest

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -19,3 +19,3 @@
       Spacer()
-      Status(kind: "ok", text: "The same · checked 4 minutes ago").id("E3")
+      Status(kind: "ok", text: "The same · checked at 18:38").id("E3")
     }
--- a/prose.md
+++ b/prose.md
@@ -2,2 +2,2 @@
 
-The picture shows Home on an ordinary day. The states S5 to S11 and the buttons of I3 and I4 are described only by their clauses.
+The picture shows Home on an ordinary day. The states S5 to S13 and the buttons of I3 and I4 are described only by their clauses.
```
