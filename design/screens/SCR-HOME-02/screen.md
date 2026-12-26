---
id: SCR-HOME-02
title: The icon beside the clock
status: active
version: 0.3.7
rev: 1
maturity: draft
area: HOME
order: 10
kind: tray icon, menu and notification
serves: [F-RUN-1, F-PLC-3, F-SAF-1 (E3), F-SAF-2 (E3)]
satisfies: [F-RUN-1.AC1, F-RUN-1.AC3, F-PLC-3.AC4]
w: 452
h: 477
hash: 07032dfc4177
pins: [definition@0.4.0]
refs: [SCR-HOME-01, UXR-GEN-004]
---

E1: Icon | the most serious status of any task that is not paused (ST-1) | tick, circling arrows, question mark, triangle, cross, moon or, when all are paused, two bars; the tooltip says it in words
E2: Menu | — | the status in words, "Open BackSync", "Update everything now", "Pause everything", one "Unplug …" entry for each connected drive, "Stop BackSync"
E3: Notification | see UXR-GEN-004 | title, one sentence, and a click opens the question; "Your backup is late" names the original, the backup, the days and the next step, and a click opens SCR-HOME-01
S1: state all away: every other place is away → the icon shows the moon and "Waiting for the NAS and Home drive"
I1: a click opens SCR-HOME-01; a right click opens the menu
I2: "Stop BackSync" asks first and says that nothing is copied until it is started again
A1: the icon can be reached with Windows + B
