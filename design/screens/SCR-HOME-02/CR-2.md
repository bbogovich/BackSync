---
id: SCR-HOME-02.CR-2
target: SCR-HOME-02
kind: correction
version: 0.3.10
date: 2026-12-26
issue: "#12"
summary: "as built (#12): releasing a drive, from the window, the menu and Windows"
pins: [definition@0.4.1]
from: 07032dfc4177
to: 7115ca023e49
---

## Clauses

@ E2 edit
~ Menu | — | the status in words, "Open BackSync", "Update everything now", "Pause everything", one "Unplug …" entry for each connected drive, {+disabled while that drive is being released, +}"Stop BackSync"
@ E3 edit
~ Notification | see UXR-GEN-004 | title, one sentence, and a click opens the question; "Your backup is late" names the original, the backup, the days and the next step, and a click opens [-SCR-HOME-01-]{+SCR-HOME-01; "The drive can be unplugged now." has the name of the drive as its title, and a click opens SCR-PLACE-01+}
@ I3 insert after I2
+ "Unplug …" releases the drive like SCR-PLACE-01.E3; when another program uses the drive, SCR-PLACE-01 opens and says so, without a notification

## Files

(none)
