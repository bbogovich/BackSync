---
id: APP-1.CR-2
target: APP-1
kind: revision
version: 0.3.29
date: 2026-12-27
issue: "#31"
summary: "as built (#31): BackSync installs, updates and removes itself for one user, and starts with Windows"
pins: [definition@0.4.3]
from: 420d5cef96a6
to: e092c46ffeab
---

## Clauses

@ W2 edit
~ closing or minimising the window leaves the icon beside the clock; [-only-]{+the app ends with+} "Stop BackSync" in the icon's [-menu-]{+menu,+} [-ends-]{+and+} [-the-]{+when+} [-app-]{+it is updated or removed (DLG-SET-03, DLG-SET-04)+}
@ W5 insert after W2
+ started by Windows, and after an update, only the icon appears; the window opens by itself only when BackSync cannot work with its own data (SCR-HOME-01.S7) or found it damaged (SCR-HOME-01.S6)

## Files

(none)
