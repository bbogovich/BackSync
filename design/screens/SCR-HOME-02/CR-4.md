---
id: SCR-HOME-02.CR-4
target: SCR-HOME-02
kind: revision
version: 0.3.18
date: 2026-12-26
issue: "#22"
summary: "as built (#22): runs start by themselves, the pause, the page of a task and the switch for the battery"
pins: [definition@0.4.1]
from: 59bfcfadec55
to: 66389a4395e7
---

## Clauses

@ E2 edit
~ Menu | — | the status in words, "Open BackSync", "Update everything now", "Pause everything",{+ which reads "Continue" during the pause,+} one "Unplug …" entry for each connected drive, disabled while that drive is being released, "Stop BackSync"
@ E3 edit
~ Notification | see UXR-GEN-004 | title, one sentence, and a click opens the question; "Your backup is late" names the original, the backup, the days and the next step, and a click opens SCR-HOME-01; "The drive can be unplugged now." has the name of the drive as its title, and a click opens SCR-PLACE-01; a large change names the original and how many files would be removed or replaced, with "Nothing was changed yet.", once for each change, and a click opens [-DLG-SAFE-02-]{+DLG-SAFE-02; "BackSync is still paused" comes once, a day after "Pause everything", and a click opens SCR-HOME-01+}

## Files

(none)
