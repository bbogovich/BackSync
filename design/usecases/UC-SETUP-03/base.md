---
id: UC-SETUP-03
title: Save a checkpoint
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SETUP
order: 110
persona: all
serves: [F-CHK-1]
realizes: [F-CHK-1.UC-1]
satisfies: [F-CHK-1.AC3, F-CHK-1.AC4]
screens: [SCR-HOME-01, DLG-SETUP-01, DLG-SETUP-02, DLG-SETUP-03, DLG-SETUP-05, SCR-TASK-01]
flow: FL-SETUP-01
hash: 8e595825da8a
pins: [definition@0.2.0]
---

G1: A complete dated copy exists that nothing will change.
P1: The drive is connected.
T1: The user clicks "Add a task", or "Save one now" on an existing checkpoint task.
S1: On DLG-SETUP-01 the user chooses "Save a checkpoint".
S2: On DLG-SETUP-02 the user picks the folder and the drive.
S3: On DLG-SETUP-03 the user chooses "Only when I ask" or a reminder such as "Every month".
S4: The user clicks "Start" on DLG-SETUP-05, and the first checkpoint is saved.
X1: S2 — the drive cannot share unchanged files between checkpoints → the user is told that each checkpoint needs the full space
X2: S4 — the drive is removed → the checkpoint is marked unfinished and is completed or removed next time
O1: The checkpoint is listed with its date, number of files and size.
<!-- file: prose.md -->
The first checkpoint takes as long as copying the folder. Later ones are much quicker on a drive formatted as NTFS.
