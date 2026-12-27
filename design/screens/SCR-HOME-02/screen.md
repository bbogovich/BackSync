---
id: SCR-HOME-02
title: The icon beside the clock
status: active
version: 0.3.26
rev: 7
maturity: draft
area: HOME
order: 10
kind: tray icon, menu and notification
serves: [F-RUN-1, F-PLC-3, F-SAF-1 (E3), F-SAF-2 (E3)]
satisfies: [F-RUN-1.AC1, F-RUN-1.AC3, F-PLC-3.AC4]
w: 452
h: 477
hash: 809d1ec1f467
pins: [definition@0.4.3]
refs: [DLG-PLACE-01, DLG-SAFE-01, DLG-SAFE-02, SCR-HOME-01, SCR-PLACE-01, UXR-GEN-004]
---

E1: Icon | the most serious status of any task that is not paused (ST-1) | tick, circling arrows, question mark, triangle, cross, moon or, when all are paused, two bars; the tooltip says it in words
E2: Menu | — | the status in words, "Open BackSync", "Update everything now", which saves no checkpoints, "Pause everything", which reads "Continue" during the pause, one "Unplug …" entry for each connected drive, disabled while that drive is being released, "Stop BackSync"
E3: Notification | see UXR-GEN-004 | title, one sentence, and a click opens what it is about: a file with two versions or one changed and deleted opens DLG-SAFE-01 at that file; a first run that waits, and several questions of one run told as one, open the window at the first of them; a question about a drive opens DLG-PLACE-01; "Your backup is late" names the original, the backup, the days and the next step, and "Your backup has a problem" names the folder, and both open SCR-HOME-01; a drive or folder that was away has its name as the title, with "It was away, and is up to date again."; "The drive can be unplugged now." has the name of the drive as its title, and a click opens SCR-PLACE-01; a large change names the original and how many files would be removed or replaced, with "Nothing was changed yet.", once for each change, and a click opens DLG-SAFE-02; "BackSync is still paused" comes once, a day after "Pause everything", and a click opens SCR-HOME-01; "Home drive needs a check" comes once, 6 months after the last check of a drive or NAS, also when it is away, and a click opens SCR-PLACE-01
S1: state all away: every other place is away → the icon shows the moon, and the tooltip and the menu say "Away", with when the task was last up to date
I1: a left click opens the window (SCR-HOME-01, or the page that was left open); a right click opens the menu
I2: "Stop BackSync" asks first and says that nothing is copied until it is started again
I3: "Unplug …" releases the drive like SCR-PLACE-01.E3; when another program uses the drive, SCR-PLACE-01 opens and says so, without a notification
A1: the icon can be reached with Windows + B
