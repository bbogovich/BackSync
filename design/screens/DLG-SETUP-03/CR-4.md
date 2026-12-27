---
id: DLG-SETUP-03.CR-4
target: DLG-SETUP-03
kind: revision
version: 0.3.21
date: 2026-12-27
issue: "#23"
summary: "as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed"
pins: [definition@0.4.3]
from: fc9f2827f37c
to: f17de8bec6d7
---

## Clauses

@ E2 replace
- Repeat | — | only for a checkpoint, hidden until checkpoints can be saved: "Only when I ask", "Every week", "Every month", "Every 3 months"
+ Repeat | — | only for a checkpoint: "Only when I ask"; "Every week", "Every month" and "Every 3 months" are hidden until checkpoints can be repeated

## Files

(none)
