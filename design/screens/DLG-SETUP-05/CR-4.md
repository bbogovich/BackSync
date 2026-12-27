---
id: DLG-SETUP-05.CR-4
target: DLG-SETUP-05
kind: revision
version: 0.3.21
date: 2026-12-27
issue: "#23"
summary: "as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed"
pins: [definition@0.4.3]
from: 8e274b048120
to: 4bd97baf2463
---

## Clauses

@ S1 replace
- state checkpoint: only once checkpoints can be saved → "Each checkpoint needs the full 212 GB"
+ state checkpoint: → "Each checkpoint needs the full 212 GB.", with "on each place" when there are several; E1 says that the first is saved now, and E3 that no finished checkpoint is changed, or deleted by itself
@ I2 edit
~ "Start" creates the task and starts it when it is [-automatic;-]{+automatic or a checkpoint, whose first one is saved at once;+} the dialog closes and the task appears on SCR-HOME-01

## Files

(none)
