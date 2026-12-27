---
id: DLG-SETUP-02
title: "Add a task: which folders?"
status: active
version: 0.3.19
rev: 4
maturity: draft
area: SETUP
order: 30
kind: dialog
over: [SCR-HOME-01]
serves: [F-PLC-1, F-BAK-2 (E3), F-SET-1]
satisfies: [F-PLC-1.AC1, F-PLC-1.AC3, F-SET-1.AC2, F-SET-1.AC4]
w: 754
h: 570
hash: 79ab92cfc7a4
pins: [definition@0.4.2]
refs: [DLG-PLACE-01, DLG-SETUP-01, DLG-SETUP-04]
---

E1: From | — | "The folder to protect", or "First folder" when two folders are kept the same; a box for the path, typed or pasted and taken with Enter or on leaving it, with the place by its name under it; "Choose…" offers "This computer", each NAS of which a folder is in use and the connected drives by name, each opening the Windows folder picker there, and "Type a network path…", which goes to the box, for one such as `\\nas\documents`
E2: To | — | "Where the backup goes", or "Second folder"; like E1; for a whole drive, a new folder with the task's name is taken, and a sentence says that it is made on "Start"
E3: Add another drive | — | only for a backup; adds one more place, with "Remove this place"
E4: Room needed | sizes of the folder and the place | "Needs 212 GB · 1.4 TB free", under each place
E5: Name | the folder's name | how the task is called on Home
E6: Check again | shown with a refusal | looks at all folders again, after the cause was put right
S1: state does not fit: → the reason under the folder, with the free and the missing amount; Next is off
S2: state impossible: the folders are one or one is inside the other, a backup would share its destination with another task, tasks would lead in a circle, or the place is a whole drive or share with no folder to take instead (E2) → the reason, with the name of the other task; Next is off
S3: state large files: the place cannot hold files of 4 GB or more → names the largest file; Next is off
S4: state online-only files: OneDrive keeps files online only → "38 files are not on this computer and cannot be copied", with how to change that; Next stays on
S5: state looking: the folders are looked at after each change → "Looking at the folders…"; Next is off until it ends
I1: entry: Next on DLG-SETUP-01
I2: a drive that is not known yet has the button "Name this drive…", which opens DLG-PLACE-01; Next is off until it has a name
I3: Next, when both folders of a "same" task contain files → compares them here (DLG-SETUP-04.S1), then opens DLG-SETUP-04
A1: errors are announced when they appear and are linked to the field
