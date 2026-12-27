---
id: UC-SET-01
title: Move to a new computer
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SET
order: 10
persona: all
serves: [F-RST-1]
realizes: [F-RST-1.UC-2]
satisfies: [F-RST-1.AC4]
screens: [SCR-SET-01, SCR-HOME-01, SCR-REST-01]
hash: 9003b56e09fe
pins: [definition@0.2.0]
---

G1: The files and the tasks are on a new laptop.
P1: A backup drive is connected and BackSync is installed.
T1: The user opens "Settings" and clicks "Load from a drive…".
S1: On SCR-SET-01 the user picks the drive.
S2: The tasks appear on SCR-HOME-01, paused, with a note for each folder that does not exist on this computer.
S3: On SCR-REST-01 the user puts the files back, from a checkpoint or from the live backup.
S4: The user clicks "Continue" on SCR-HOME-01.
X1: S2 — the folder has another path on this computer → the user picks the new one
X2: S4 — the folder is still empty → the large-change question protects the backup
O1: The new laptop has the files and carries on the tasks.
<!-- file: prose.md -->
The tasks start paused on purpose: an empty new laptop must never be taken for a folder whose files were deleted.
