---
id: FL-TASK-01
title: Running a task by hand
status: active
version: 0.3.19
rev: 0
maturity: draft
area: TASK
realizes: UC-TASK-01
serves: [F-RUN-2]
hash: 59595479a47b
pins: [definition@0.4.2]
---

N1: start "Open a task" [SCR-HOME-01] → N2
N2: action "Show me first" [SCR-TASK-01] → N3
N3: decision "Is there something to do?" [DLG-TASK-01] → N4 "yes" | N5 "no"
N4: action "Do this now" [DLG-TASK-01] → N6
N5: end "Both sides already agree"
N6: end "The task has run" [SCR-TASK-01]
