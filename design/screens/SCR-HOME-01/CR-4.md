---
id: SCR-HOME-01.CR-4
target: SCR-HOME-01
kind: correction
version: 0.3.6
date: 2026-12-26
issue: "#8"
summary: "as built (#8): the first-run answer, conflicts, what stays, folder times, and the state on Home"
pins: [definition@0.4.0]
from: f7471f8528c8
to: 22aa25bf79c4
---

## Clauses

@ S10 edit
~ state skipped: files were not [-copied-]{+copied, replaced or removed+} → the status counts them, and a sentence names the first and what to do; it gives the exact reason when all are open in another program, or all lack room, and otherwise the possible ones; for open files it says that BackSync tries again by itself while it does
@ S11 insert after S10
+ state first match: the backup folder already holds files that differ from the original or that it lacks → the status is "Needs you", and a sentence names the folder, says how many files have to be replaced and how many removed, that nothing has been changed yet, and that these files are kept for 30 days and where
@ I4 insert after I3
+ "Replace or remove 12 files and update", only in S11 → starts the run with this answer; without the click nothing is changed, and "Update now" asks again

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -2,2 +2,2 @@
 
-The picture shows Home on an ordinary day. The states S5 to S10 and the button of I3 are described only by their clauses.
+The picture shows Home on an ordinary day. The states S5 to S11 and the buttons of I3 and I4 are described only by their clauses.
```
