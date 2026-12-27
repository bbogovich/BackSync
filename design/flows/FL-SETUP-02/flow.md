---
id: FL-SETUP-02
title: Setting up a backup
status: active
version: 0.3.19
rev: 0
maturity: draft
area: SETUP
realizes: UC-SETUP-02
serves: [F-BAK-1, F-SET-1]
hash: e782fae806e6
pins: [definition@0.4.2]
---

N1: start "Add a task" [SCR-HOME-01] → N2
N2: action "Choose a backup" [DLG-SETUP-01] → N3
N3: action "Pick the folder and one or more places" [DLG-SETUP-02] → N4
N4: decision "Is a drive new?" → N5 "yes" | N6 "no"
N5: action "Name it" [DLG-PLACE-01] → N6
N6: action "Choose when it runs" [DLG-SETUP-03] → N7
N7: action "Read the summary and start" [DLG-SETUP-05] → N8
N8: end "The task is on Home"
