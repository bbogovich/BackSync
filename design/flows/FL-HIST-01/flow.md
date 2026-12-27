---
id: FL-HIST-01
title: Looking something up
status: active
version: 0.3.19
rev: 0
maturity: draft
area: HIST
realizes: UC-HIST-01
serves: [F-HLT-2]
hash: b8d0e9aed734
pins: [definition@0.4.2]
---

N1: start "Something is to be found out" → N2
N2: decision "A file, or a drive?" → N3 "a file" | N4 "a drive"
N3: action "Search for the file" [SCR-HIST-01] → N5
N4: action "Check this drive" [SCR-PLACE-01] → N5
N5: end "The answer is on the screen" [SCR-HIST-01]
