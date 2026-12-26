---
id: DLG-SETUP-03
title: "Add a task: when?"
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SETUP
order: 40
kind: dialog
over: [SCR-HOME-01]
serves: [F-RUN-2, F-BAK-2 (E3), F-CHK-1 (E2), F-SAF-3 (E4)]
satisfies: [F-RUN-2.AC1, F-BAK-2.AC4, F-SAF-3.AC3]
w: 754
h: 510
hash: f08756abbb4a
pins: [definition@0.2.0]
---

E1: Automatically or Only when I ask | — | "Automatically" copies changes whenever the places are connected
E2: Repeat | — | only for a checkpoint: "Only when I ask", "Every week", "Every month", "Every 3 months"
E3: Remind me | — | per drive: 7, 14, 30, 45 or 90 days without an update; 7 to start with, 45 when "This drive is kept somewhere else" is ticked
E4: Keep removed files for | — | 7, 30 or 90 days, or "Do not keep them", which shows a warning; 30 to start with; not for a checkpoint
S1: state checkpoint: → E1, E3 and E4 are replaced by E2
I1: entry: Next on DLG-SETUP-02, or on DLG-SETUP-04
I2: Next opens DLG-SETUP-05
A1: each choice has its explanation as its description
