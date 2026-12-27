---
id: FL-REST-01
title: Getting files back
status: active
version: 0.1.0
rev: 0
maturity: draft
area: REST
order: 250
realizes: UC-REST-01
serves: [F-RST-1, F-SAF-3]
hash: 72ca567dd46c
pins: [definition@0.2.0]
---

N1: start "Something is missing or wrong" → N2
N2: decision "Did it happen in the last 30 days?" → N3 "yes" | N4 "no, or not sure"
N3: action "Look under Recently removed" [SCR-REST-01] → N5
N4: action "Pick a checkpoint from before it happened" [SCR-REST-01] → N6
N5: decision "Is it there?" → N7 "yes" | N4 "no"
N6: action "Look at the deleted and changed files" [SCR-REST-01] → N7
N7: action "Tick the files and put them back" [SCR-REST-01] → N8
N8: end "Files are back; present versions are set aside"
<!-- file: prose.md -->
Both ways are on the same screen.
