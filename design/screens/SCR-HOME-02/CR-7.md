---
id: SCR-HOME-02.CR-7
target: SCR-HOME-02
kind: revision
version: 0.3.26
date: 2026-12-27
issue: "#28"
summary: "as built (#28): checking a drive, what counts as damaged, copying again, giving way, the reminder"
pins: [definition@0.4.3]
from: a9941bc5cf6e
to: 809d1ec1f467
---

## Clauses

@ E3 edit
~ Notification | see UXR-GEN-004 | title, one sentence, and a click opens what it is about: a file with two versions or one changed and deleted opens DLG-SAFE-01 at that file; a first run that waits, and several questions of one run told as one, open the window at the first of them; a question about a drive opens DLG-PLACE-01; "Your backup is late" names the original, the backup, the days and the next step, and "Your backup has a problem" names the folder, and both open SCR-HOME-01; a drive or folder that was away has its name as the title, with "It was away, and is up to date again."; "The drive can be unplugged now." has the name of the drive as its title, and a click opens SCR-PLACE-01; a large change names the original and how many files would be removed or replaced, with "Nothing was changed yet.", once for each change, and a click opens DLG-SAFE-02; "BackSync is still paused" comes once, a day after "Pause everything", and a click opens [-SCR-HOME-01-]{+SCR-HOME-01; "Home drive needs a check" comes once, 6 months after the last check of a drive or NAS, also when it is away, and a click opens SCR-PLACE-01+}

## Files

(none)
