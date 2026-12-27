---
id: FL-PLACE-03
title: Taking a drive away
status: active
version: 0.3.19
rev: 0
maturity: draft
area: PLACE
realizes: UC-PLACE-02
serves: [F-PLC-3]
hash: a363db0132b4
pins: [definition@0.4.2]
---

N1: start "Unplug is chosen" [SCR-HOME-02] → N2
N2: action "Finish or give up the current file and ask Windows to release the drive" [SCR-PLACE-01] → N3
N3: decision "Did Windows confirm it?" → N4 "yes" | N5 "no"
N4: end "The drive can be unplugged"
N5: action "Say what still holds the drive" [SCR-PLACE-01] → N6
N6: end "The user tries again later"
