---
id: DLG-SETUP-02
title: "Add a task: which folders?"
status: active
version: 0.3.13
rev: 2
maturity: draft
area: SETUP
order: 30
kind: dialog
over: [SCR-HOME-01]
serves: [F-PLC-1, F-BAK-2 (E3), F-SET-1]
satisfies: [F-PLC-1.AC1, F-PLC-1.AC3, F-SET-1.AC2, F-SET-1.AC4]
w: 754
h: 570
hash: 8e0fec788e02
pins: [definition@0.4.1]
refs: [DLG-PLACE-01, DLG-SETUP-01]
---

E1: From | — | "The folder to protect", or "First folder" when two folders are kept the same; "Choose…" offers This laptop, NAS and connected drives by name, and "Type a network path…" for one such as `\\nas\documents`
E2: To | — | "Where the backup goes", or "Second folder"; for a drive, a folder with the task's name is suggested
E3: Add another drive | — | only for a backup; adds one more place
E4: Room needed | sizes of the folder and the place | "Needs 212 GB · 1.4 TB free"
E5: Name | the folder's name | how the task is called on Home
S1: state does not fit: → "Home drive has 90 GB free and 212 GB are needed"; Next is off
S2: state impossible: the folders are one or one is inside the other, a backup would share its destination with another task, tasks would lead in a circle, or the place is a whole drive or share → the reason, with the name of the other task or a folder to take instead; Next is off
S3: state large files: the place cannot hold files of 4 GB or more → names the largest file; Next is off
S4: state online-only files: OneDrive keeps files online only → "38 files are not on this laptop and cannot be backed up", with how to change that
I1: entry: Next on DLG-SETUP-01
I2: a drive that is not known yet opens DLG-PLACE-01 first
A1: errors are announced when they appear and are linked to the field
