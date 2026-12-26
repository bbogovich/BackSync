---
id: SCR-HOME-01.CR-3
target: SCR-HOME-01
kind: correction
version: 0.3.5
date: 2026-12-26
issue: "#6"
summary: "as built (#6): retry times, room for a run, the names and records of set-aside files, putting an earlier version back, and the states of Home for skipped files and too little room"
pins: [definition@0.4.0]
from: ea1ce822478f
to: f7471f8528c8
---

## Clauses

@ meta.serves
- [F-HLT-1, F-RUN-1, F-RUN-3, F-SAF-1 (E1 S4)]
+ [F-HLT-1, F-RUN-1, F-RUN-3, F-SAF-1 (E1 S4), F-SAF-3 (S9 I3)]
@ S9 insert after S8
+ state no room: the drive has too little room for a run → the status is "Problem", and a sentence says that nothing was copied, on which drive and how much more is needed; when the oldest set-aside files would make up for it, it also says how many and how much, and that deleting them cannot be undone
@ S10 insert after S9
+ state skipped: files were not copied → the status counts them, and a sentence names the first and what to do; it gives the exact reason when all are open in another program, or all lack room, and otherwise the possible ones; for open files it says that BackSync tries again by itself while it does
@ I3 insert after I2
+ "Delete 12 files kept there and update", only in S9 with an offer → deletes the files named, then starts the run; nothing is deleted without this click

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -1 +1,3 @@
 Answers one question: are my files safe?
+
+The picture shows Home on an ordinary day. The states S5 to S10 and the button of I3 are described only by their clauses.
```
