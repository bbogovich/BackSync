---
id: UC-SETUP-02
title: Set up a backup to one or more drives
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SETUP
order: 100
persona: all
serves: [F-BAK-1, F-BAK-2, F-SET-1, F-PLC-2]
realizes: [F-BAK-1.UC-1, F-BAK-1.UC-2, F-SET-1.UC-1]
satisfies: [F-BAK-1.AC3, F-BAK-2.AC3, F-SET-1.AC4]
screens: [SCR-HOME-01, DLG-SETUP-01, DLG-SETUP-02, DLG-PLACE-01, DLG-SETUP-03, DLG-SETUP-05]
flow: FL-SETUP-01
hash: 1328d3720370
pins: [definition@0.2.0]
---

G1: A folder, on the laptop or on the NAS, always has a current copy on one or more drives.
P1: The original folder can be reached and the first drive is connected.
T1: The user clicks "Add a task" on SCR-HOME-01.
S1: On DLG-SETUP-01 the user chooses "Keep a backup up to date".
S2: On DLG-SETUP-02 the user picks the folder to protect.
S3: The user picks the drive for the backup; a new drive is given a name on DLG-PLACE-01.
S4: The user adds more drives with "Add another drive", or later from the task.
S5: On DLG-SETUP-03 the user sets when it runs and after how many days to be reminded, for each drive.
S6: The user reads the summary on DLG-SETUP-05 and clicks "Start".
X1: S3 — the drive cannot hold files as large as the largest one → a warning names the file and suggests another drive
X2: S3 — a second drive is not at hand → it is added later; the backup starts with the first
O1: The backup is running; each drive shows its own date.
<!-- file: prose.md -->
Backing up the NAS is the same task with a NAS folder as the original. Nothing is stored on the laptop in between.
