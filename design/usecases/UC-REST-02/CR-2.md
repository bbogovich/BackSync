---
id: UC-REST-02.CR-2
target: UC-REST-02
kind: correction
version: 0.3.19
date: 2026-12-27
issue: "#35"
summary: "design audit: how long removed versions are kept, as the definition says (#35)"
pins: [definition@0.4.2]
from: cb7a3eeb41f6
to: a774c3ae7ff2
---

## Clauses

@ P1 replace
- It happened less than 30 days ago.
+ It happened within the number of days for which the task keeps removed files, 30 unless changed.

## Files

(none)
