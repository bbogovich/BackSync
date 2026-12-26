---
id: DLG-SETUP-02.CR-2
target: DLG-SETUP-02
kind: revision
version: 0.3.13
date: 2026-12-26
issue: "#15"
summary: "as built (#15): order of tasks, circles of any kind, and a refused folder stays as it was"
pins: [definition@0.4.1]
from: 225ab67a0b51
to: 8e0fec788e02
---

## Clauses

@ S2 replace
- state impossible: one folder is inside the other, or the same place is used by another task as a destination → the reason; Next is off
+ state impossible: the folders are one or one is inside the other, a backup would share its destination with another task, tasks would lead in a circle, or the place is a whole drive or share → the reason, with the name of the other task or a folder to take instead; Next is off

## Files

(none)
