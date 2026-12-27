---
id: FL-SETUP-01
title: Which kind of task
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SETUP
order: 220
realizes: UC-SETUP-01
serves: [F-SET-1]
hash: bb8ca4eb906b
pins: [definition@0.4.2, design@0.3.19]
---

N1: start "Add a task" [SCR-HOME-01] → N2
N2: decision "What do you want to do?" [DLG-SETUP-01] → N3 "keep two folders the same" | N4 "keep a backup up to date" | N5 "save a checkpoint"
N3: action "Pick the first and the second folder" [DLG-SETUP-02] → N6
N4: action "Pick the folder and one or more drives" [DLG-SETUP-02] → N8
N5: action "Pick the folder and the drive" [DLG-SETUP-02] → N8
N6: action "Compare both folders" → N7
N7: decision "Do both contain files?" → N9 "yes" | N8 "no"
N8: action "Choose when it runs" [DLG-SETUP-03] → N10
N9: action "Say what to do with files that differ" [DLG-SETUP-04] → N8
N10: action "Read the summary" [DLG-SETUP-05] → N11
N11: end "The task starts"
