---
id: FL-SET-01
title: Moving to a new computer
status: active
version: 0.3.28
rev: 1
maturity: draft
area: SET
realizes: UC-SET-01
serves: [F-RST-1]
hash: 503daebb8451
pins: [definition@0.4.3]
refs: [DLG-SET-01, SCR-HOME-01, SCR-REST-01]
---

N1: start "BackSync is installed on a new laptop" → N2
N2: action "Load the settings from a backup drive" [DLG-SET-01] → N3
N3: action "Put the files back" [SCR-REST-01] → N4
N4: action "Continue" [SCR-HOME-01] → N5
N5: end "The tasks carry on"
