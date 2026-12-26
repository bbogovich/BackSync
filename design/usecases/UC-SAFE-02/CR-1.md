---
id: UC-SAFE-02.CR-1
target: UC-SAFE-02
kind: revision
version: 0.3.15
date: 2026-12-26
issue: "#18"
summary: "as built (#18): unusually large changes are held, answered for each drive, and can be put back"
pins: [definition@0.4.1]
from: 36b56d3a7b18
to: c9ded6a8d5d1
---

## Clauses

@ T1 edit
~ A notification says [-"Family-]{+"“Family+} [-photos:-]{+photos”:+} 340 files would be removed from the [-backup".-]{+backup. Nothing was changed yet."+}
@ X3 insert after X1
+ X1 — some files cannot be put back → SCR-HOME-01 names how many and one of them, and the task keeps waiting for them

## Files

(none)
