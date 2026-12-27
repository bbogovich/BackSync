---
id: UC-HOME-01.CR-1
target: UC-HOME-01
kind: clarification
version: 0.3.19
date: 2026-12-27
issue: "#35"
summary: "design audit: flows, the error dialog, the large-change screens and the copied drive (#35)"
pins: [definition@0.4.2]
from: 98e4dd5e4adb
to: fba6c068b399
---

## Clauses

@ meta.screens
- [SCR-HOME-02, SCR-HOME-01, SCR-TASK-01]
+ [SCR-HOME-02, SCR-HOME-01, SCR-TASK-01, DLG-HOME-02]
@ meta.flow
- ~
+ FL-HOME-01
@ X2 insert after X1
+ S1 — BackSync ran into an unexpected error → DLG-HOME-02 says what happened and to look at SCR-HOME-01

## Files

(none)
