---
id: FL-TASK-02
title: Changing or removing a task
status: active
version: 0.3.19
rev: 0
maturity: draft
area: TASK
realizes: UC-TASK-02
serves: [F-SET-1]
hash: 46e801c4dbd2
pins: [definition@0.4.2]
---

N1: start "Open a task" [SCR-TASK-01] → N2
N2: decision "What is to change?" → N3 "how it runs" | N4 "one more drive" | N5 "remove it"
N3: action "Change and save" [SCR-TASK-01] → N6
N4: action "Pick the folder on the drive and add" [SCR-TASK-01] → N6
N5: action "Confirm removing" [SCR-TASK-01] → N7
N6: end "The task runs as changed"
N7: end "The task is gone and the files stay" [SCR-HOME-01]
