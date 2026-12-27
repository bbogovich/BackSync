---
id: FL-SAFE-01
title: Two versions
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SAFE
order: 260
realizes: UC-SAFE-01
serves: [F-SAF-1]
hash: 856a055a5206
pins: [definition@0.4.2, design@0.3.19]
---

N1: start "A file changed on both sides" → N2
N2: decision "Are the contents the same?" → N3 "yes" | N4 "no"
N3: end "Nothing to ask"
N4: action "Keep both as they are and notify" [SCR-HOME-02] → N5
N5: gate "The user decides" [DLG-SAFE-01] → N6
N6: decision "Which one?" → N7 "one version" | N8 "both" | N9 "later"
N7: action "Copy it to the other side and set the other version aside" → N10
N8: action "Give one a second name and copy both" → N10
N9: end "The question stays on Home" [SCR-HOME-01]
N10: end "Both sides are the same"
