---
id: UXR-GEN-004.CR-1
target: UXR-GEN-004
kind: revision
version: 0.3.18
date: 2026-12-26
issue: "#22"
summary: "as built (#22): runs start by themselves, the pause, the page of a task and the switch for the battery"
pins: [definition@0.4.1]
from: f46dbb2c5bef
to: e6256285f2e8
---

## Clauses

@ C1 edit
~ BackSync MUST notify only when: a question is waiting, a backup is late or has a problem, a drive has been brought up to date after being away, [-or -]a drive can be [-unplugged.-]{+unplugged, or everything has been paused for 24 hours.+}
@ C5 insert after C4
+ A run that nobody started MUST NOT notify again of what is known: a held change, an open question or a problem is told as C2 says, however often the run is repeated.

## Files

(none)
