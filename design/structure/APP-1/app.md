---
id: APP-1
title: One window beside the clock
status: active
version: 0.3.29
rev: 2
maturity: draft
order: 10
area: GEN
serves: [F-RUN-1, F-SET-1]
hash: e092c46ffeab
pins: [definition@0.4.3]
refs: [DLG-SET-03, DLG-SET-04, SCR-HIST-01, SCR-HOME-01, SCR-HOME-02, SCR-PLACE-01, SCR-REST-01, SCR-SET-01, SCR-TASK-01]
---

V1: Home: every task with its status, and anything that needs an answer (SCR-HOME-01)
V2: Get files back: checkpoints and recently removed files (SCR-REST-01)
V3: Drives and places: every known drive and network place, so far in a window of its own (SCR-PLACE-01)
V4: History: what happened (SCR-HIST-01)
V5: Settings (SCR-SET-01)
V6: The icon beside the clock, with its menu and notifications (SCR-HOME-02)
W3: a task on Home opens its details (SCR-TASK-01) in the same window, with Back at the top
W4: a question opens as a dialog over the screen it was reached from, and is also listed on Home until it is answered
W1: there is one main window, and "Drives and places" opens beside it until the app has its navigation; opening BackSync a second time brings the main window to the front
W2: closing or minimising the window leaves the icon beside the clock; the app ends with "Stop BackSync" in the icon's menu, and when it is updated or removed (DLG-SET-03, DLG-SET-04)
W5: started by Windows, and after an update, only the icon appears; the window opens by itself only when BackSync cannot work with its own data (SCR-HOME-01.S7) or found it damaged (SCR-HOME-01.S6)
