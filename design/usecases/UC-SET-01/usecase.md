---
id: UC-SET-01
title: Move to a new computer
status: active
version: 0.3.28
rev: 2
maturity: draft
area: SET
order: 10
persona: all
serves: [F-RST-1]
realizes: [F-RST-1.UC-2]
satisfies: [F-RST-1.AC4]
screens: [SCR-SET-01, DLG-SET-01, SCR-HOME-01, SCR-REST-01]
flow: FL-SET-01
hash: 1a9a1e913e24
pins: [definition@0.4.3]
refs: [DLG-SET-01, SCR-HOME-01, SCR-REST-01]
---

G1: The files and the tasks are on a new laptop.
P1: A backup drive is connected and BackSync is installed.
T1: The user opens "Settings" and clicks "Load from a drive…".
S1: On DLG-SET-01 the user picks the copy of the old computer, sees which tasks and folders it brings, and clicks "Load".
S2: The tasks appear on SCR-HOME-01, paused; those whose folder does not exist on this computer wait for it.
S3: On SCR-REST-01 the user puts the files back, from a checkpoint or from the live backup.
S4: The user clicks "Continue" on SCR-HOME-01.
X1: S1 — a folder has another path on this computer → the user picks the new one, at once or later by loading the same copy again
X2: S4 — the folder is still empty → the first run asks before it removes or replaces anything on the backup
X3: S1 — the old computer is still in use → the dialog says that its tasks must be stopped first, because both would write to the same backup
O1: The new laptop has the files and carries on the tasks.
