---
id: FL-SAFE-02
title: An unusually large change
status: active
version: 0.3.19
rev: 0
maturity: draft
area: SAFE
realizes: UC-SAFE-02
serves: [F-SAF-2]
hash: 4e225e4f5458
pins: [definition@0.4.2]
---

N1: start "Many files are gone or changed" → N2
N2: action "Hold the run and notify" [SCR-HOME-02] → N3
N3: gate "The user decides" [DLG-SAFE-02] → N4
N4: decision "What should happen?" → N5 "go ahead" | N6 "put them back" | N7 "leave everything"
N5: end "The change is made on the other side"
N6: action "Copy the files back" [SCR-HOME-01] → N8
N7: end "The task keeps waiting" [SCR-HOME-01]
N8: end "The task goes on"
