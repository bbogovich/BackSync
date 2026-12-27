---
id: F-RUN-3.CR-1
target: F-RUN-3
kind: clarification
version: 0.4.2
date: 2026-12-27
issue: "#35"
summary: "audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added"
from: 3de140eeed1f
to: 33e46bf57e29
---

## Clauses

@ C3 replace
- Tasks run in an order that gives the newest files to the backups.
+ Waiting tasks run in this order: keeping folders the same, then backups, then checkpoints, so that a backup receives what was just brought home.
@ AC1 edit
~ Files edited on the laptop during a trip reach the NAS and the connected backup drive on [-return,-]{+return through the tasks that run by themselves,+} without the user starting anything (UC-1).

## Files

(none)
