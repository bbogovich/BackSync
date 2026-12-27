---
id: FL-PLACE-01
title: Is this a drive I know?
status: active
version: 0.1.0
rev: 0
maturity: draft
area: PLACE
order: 230
realizes: UC-PLACE-01
serves: [F-PLC-2]
hash: b33f2cbc340d
pins: [definition@0.4.2, design@0.3.19]
---

N1: start "A drive is connected" → N2
N2: decision "Does it carry a BackSync marker?" → N3 "yes" | N5 "no"
N3: decision "Does the partition serial number match?" → N4 "yes" | N7 "no"
N4: decision "Is a second drive with the same marker connected?" → N9 "no" | N7 "yes"
N5: decision "Do partition and hardware serial numbers match a known drive?" → N6 "yes" | N8 "no"
N6: action "Write the marker again" → N9
N7: action "Ask: the same drive, a copy, or something new?" [DLG-PLACE-01] → N10
N8: end "Leave it alone"
N9: end "Start its tasks"
N10: decision "What does the user say?" → N9 "the same drive" | N8 "leave it alone"
