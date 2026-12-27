---
id: FL-SETUP-03
title: Saving a checkpoint
status: active
version: 0.3.19
rev: 0
maturity: draft
area: SETUP
realizes: UC-SETUP-03
serves: [F-CHK-1]
hash: 0dba77093d9f
pins: [definition@0.4.2]
---

N1: start "Add a task" [SCR-HOME-01] → N2
N2: action "Choose a checkpoint" [DLG-SETUP-01] → N3
N3: action "Pick the folder and the drive" [DLG-SETUP-02] → N4
N4: action "Choose when to repeat it" [DLG-SETUP-03] → N5
N5: action "Read the summary and start" [DLG-SETUP-05] → N6
N6: end "The checkpoint is listed" [SCR-TASK-01]
