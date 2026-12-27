---
id: F-HLT-1.CR-1
target: F-HLT-1
kind: clarification
version: 0.4.2
date: 2026-12-27
issue: "#35"
summary: "audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added"
from: 07e89d77913b
to: 123cd0457723
---

## Clauses

@ C2 edit
~ When that is longer ago than the reminder time, BackSync says so, [-again-]{+once+} [-and-]{+a+} [-again,-]{+day,+} until it is solved.
@ AC1 edit
~ A backup drive not brought up to date within its reminder time, 7 days unless changed, turns the overall status to a [-warning-]{+warning, and after twice that time to a problem+} (UC-1).

## Files

(none)
