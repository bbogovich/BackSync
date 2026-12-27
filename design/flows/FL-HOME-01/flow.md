---
id: FL-HOME-01
title: Is all well?
status: active
version: 0.3.19
rev: 0
maturity: draft
area: HOME
realizes: UC-HOME-01
serves: [F-HLT-1]
hash: d8bd4bbc756b
pins: [definition@0.4.2]
---

N1: start "The user looks at the icon, or is notified" [SCR-HOME-02] → N2
N2: action "Open the window and read the tasks" [SCR-HOME-01] → N3
N3: decision "Does anything need the user?" → N4 "yes" | N6 "no"
N4: action "Read what it is and do it" [SCR-HOME-01] → N5
N5: action "Open a task to see each side" [SCR-TASK-01] → N6
N6: end "The user knows where things stand"
