---
id: F-SET-1.CR-1
target: F-SET-1
kind: clarification
version: 0.4.2
date: 2026-12-27
issue: "#35"
summary: "audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added"
from: 93163e1f3a12
to: fa9905201889
---

## Clauses

@ AC2 replace
- A pair of folders that cannot work, such as a folder inside the other, is refused with the reason (UC-1).
+ Folders that cannot work together are refused with the reason: one folder twice, a folder inside the other, a whole drive as destination, a folder that a backup and another task would both write to, or tasks that would pass changes on in a circle (UC-1).

## Files

(none)
