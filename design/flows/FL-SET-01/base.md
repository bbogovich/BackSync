---
id: FL-SET-01
title: Moving to a new computer
status: active
version: 0.3.19
rev: 0
maturity: draft
area: SET
realizes: UC-SET-01
serves: [F-RST-1]
hash: 4964092fd65d
pins: [definition@0.4.2]
---

N1: start "BackSync is installed on a new laptop" → N2
N2: action "Load the settings from a backup drive" [SCR-SET-01] → N3
N3: action "Put the files back" [SCR-REST-01] → N4
N4: action "Continue" [SCR-HOME-01] → N5
N5: end "The tasks carry on"
<!-- file: prose.md -->
Not built yet. The tasks arrive paused.
