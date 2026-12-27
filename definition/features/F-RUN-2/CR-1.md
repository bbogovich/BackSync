---
id: F-RUN-2.CR-1
target: F-RUN-2
kind: clarification
version: 0.4.2
date: 2026-12-27
issue: "#35"
summary: "audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added"
from: 68619f9e21da
to: 54c0b4689129
---

## Clauses

@ C2 edit
~ Any task can also be started, paused and stopped by [-hand.-]{+hand, and all runs that nobody asked for can be paused together.+}
@ AC4 insert after AC3
+ A pause of one task or of everything holds its automatic runs until it is ended, also after a restart, while runs the user starts still happen; after 24 hours of pausing everything BackSync reminds the user once (UC-1).

## Files

(none)
