---
id: SCR-HOME-01.CR-1
target: SCR-HOME-01
kind: correction
version: 0.3.3
date: 2026-12-26
issue: "#3"
summary: "as built (#3): licences confirmed; Home shows the last success and the states of a damaged or unusable store"
pins: [definition@0.4.0]
from: 5ece09af7ec2
to: bb93e23a59c8
---

## Clauses

@ E3 edit
~ Task status | ST-1 | icon, word and the time of the last complete {+check; before the first +}check{+ after a start, "Not checked since BackSync started" and when the task was last up to date+}
@ S6 insert after S5
+ state memory damaged: what BackSync remembers was damaged and started again → the attention bar says so, that no file was touched, where the damaged data is kept, and that the folders must be compared again; it stays until BackSync is stopped
@ S7 insert after S6
+ state memory unusable: a newer BackSync wrote it, or it could not be opened → the attention bar says which, where the data is and what to do; the status is "Problem" and nothing can be started

## Files

(none)
