---
id: UC-SET-01.CR-2
target: UC-SET-01
kind: revision
version: 0.3.28
date: 2026-12-27
issue: "#30"
summary: "as built (#30): files to leave out and what happens when the list changes, the copy of the settings on each backup drive, loading it on a new computer, about and report"
pins: [definition@0.4.3]
from: 34fd81fbd0e1
to: 1a9a1e913e24
---

## Clauses

@ meta.screens
- [SCR-SET-01, SCR-HOME-01, SCR-REST-01]
+ [SCR-SET-01, DLG-SET-01, SCR-HOME-01, SCR-REST-01]
@ S1 replace
- On SCR-SET-01 the user picks the drive.
+ On DLG-SET-01 the user picks the copy of the old computer, sees which tasks and folders it brings, and clicks "Load".
@ S2 edit
~ The tasks appear on SCR-HOME-01, [-paused,-]{+paused;+} [-with-]{+those+} [-a note for each-]{+whose+} folder[- that-] does not exist on this [-computer.-]{+computer wait for it.+}
@ X1 edit
~ [-S2-]{+S1+} — [-the-]{+a+} folder has another path on this computer → the user picks the new [-one-]{+one, at once or later by loading the same copy again+}
@ X2 edit
~ S4 — the folder is still empty → the [-large-change-]{+first+} [-question-]{+run+} [-protects-]{+asks before it removes or replaces anything on+} the backup
@ X3 insert after X2
+ S1 — the old computer is still in use → the dialog says that its tasks must be stopped first, because both would write to the same backup

## Files

(none)
