---
id: UC-SETUP-03
title: Save a checkpoint
status: active
version: 0.3.19
rev: 2
maturity: draft
area: SETUP
order: 110
persona: all
serves: [F-CHK-1]
realizes: [F-CHK-1.UC-1]
satisfies: [F-CHK-1.AC3, F-CHK-1.AC4]
screens: [SCR-HOME-01, DLG-SETUP-01, DLG-SETUP-02, DLG-SETUP-03, DLG-SETUP-05, SCR-TASK-01]
flow: FL-SETUP-03
hash: 512d5a52a68e
pins: [definition@0.4.2]
refs: [DLG-SETUP-01, DLG-SETUP-02, DLG-SETUP-03, DLG-SETUP-05]
---

G1: A complete dated copy exists that nothing will change.
P1: The drive is connected.
T1: The user clicks "Add a task", or "Save one now" on an existing checkpoint task.
S1: On DLG-SETUP-01 the user chooses "Save a checkpoint".
S2: On DLG-SETUP-02 the user picks the folder and the drive.
S3: On DLG-SETUP-03 the user chooses "Only when I ask" or a reminder such as "Every month".
S4: The user clicks "Start" on DLG-SETUP-05, and the first checkpoint is saved.
X1: S2 — the drive has too little room for one checkpoint → the missing amount is shown and Next stays off
X2: S4 — the drive is removed → the checkpoint is marked unfinished and is completed or removed next time
O1: The checkpoint is listed with its date, number of files and size.
