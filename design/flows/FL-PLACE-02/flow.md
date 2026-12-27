---
id: FL-PLACE-02
title: Coming home
status: active
version: 0.1.0
rev: 0
maturity: draft
area: PLACE
order: 240
realizes: UC-PLACE-03
serves: [F-RUN-3]
hash: db43f9fd6b7a
pins: [definition@0.4.2, design@0.3.19]
---

N1: start "The NAS can be reached again" → N2
N2: action "Compare laptop and NAS with the last agreed state" → N3
N3: decision "Was a file changed on both sides?" → N4 "yes" | N5 "no"
N4: action "Set that file aside for a question" [DLG-SAFE-01] → N5
N5: action "Exchange all other changes" → N6
N6: decision "Is a backup drive connected?" → N7 "yes" | N8 "no"
N7: action "Update its backups" → N9
N8: end "Backups wait for the drive"
N9: end "Everything is up to date" [SCR-HOME-01]
