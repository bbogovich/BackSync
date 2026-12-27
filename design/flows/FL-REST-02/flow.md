---
id: FL-REST-02
title: Bringing back a recently removed file
status: active
version: 0.3.19
rev: 0
maturity: draft
area: REST
realizes: UC-REST-02
serves: [F-SAF-3]
hash: 828f15e05c54
pins: [definition@0.4.3, design@0.3.19]
---

N1: start "A file is missing or was replaced" → N2
N2: action "Open Recently removed and search" [SCR-REST-01] → N3
N3: action "Tick the file and put it back" [SCR-REST-01] → N4
N4: end "The file is in its old folder"
