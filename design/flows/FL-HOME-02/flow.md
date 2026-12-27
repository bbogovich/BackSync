---
id: FL-HOME-02
title: Pause, continue or stop
status: active
version: 0.3.19
rev: 0
maturity: draft
area: HOME
realizes: UC-HOME-02
serves: [F-RUN-2]
hash: 382a9fb86e68
pins: [definition@0.4.2]
---

N1: start "Nothing is to be copied for a while" → N2
N2: decision "What is to wait?" → N3 "everything" | N5 "one task" | N6 "BackSync is to end"
N3: action "Pause everything" [SCR-HOME-01] → N4
N4: action "Continue" [SCR-HOME-02] → N8
N5: action "Pause this task, and later continue it" [SCR-TASK-01] → N8
N6: gate "Confirm stopping" [DLG-HOME-01] → N7
N7: end "Nothing is copied until BackSync is started again"
N8: end "Tasks run by themselves again"
