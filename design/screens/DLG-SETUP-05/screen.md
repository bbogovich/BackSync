---
id: DLG-SETUP-05
title: "Add a task: summary"
status: active
version: 0.3.22
rev: 5
maturity: draft
area: SETUP
order: 60
kind: dialog
over: [SCR-HOME-01]
serves: [F-SET-1, F-CHK-1 (S1)]
satisfies: [F-SET-1.AC3, F-CHK-1.AC3]
w: 754
h: 466
hash: 178b4a8f27cb
pins: [definition@0.4.3]
refs: [DLG-SETUP-02, DLG-SETUP-03, DLG-SETUP-04, SCR-HOME-01]
---

E1: What BackSync will do | the answers given | two to four full sentences with the friendly names: what is copied where and when, for an automatic task that a place which is not connected is brought up to date the next time it is, and the answer of DLG-SETUP-04
E2: What happens to deleted files | the purpose | one sentence
E3: What BackSync will never do | the purpose | one sentence that starts with "BackSync will never"
E4: The first run | the comparison or the size | number of files and size; the time left is shown on SCR-HOME-01 once copying has begun
S1: state checkpoint: → "Each checkpoint needs the full 212 GB.", with "on each place" when there are several; E1 says that the first is saved now, when the others are (DLG-SETUP-03.E2) and that one which is due while a place is away is saved when the place is connected again, and E3 that no finished checkpoint is changed, or deleted by itself
S2: state not started: the task could not be set up although no folder is to blame → "BackSync could not set up “Family photos”. Try again.", and nothing was created
I1: entry: Next on DLG-SETUP-03
I2: "Start" creates the task and starts it when it is automatic or a checkpoint, whose first one is saved at once; the dialog closes and the task appears on SCR-HOME-01
I3: "Start" that is refused, because something changed since the folders were looked at → back to DLG-SETUP-02 with the reason at the folder it concerns; nothing was created
A1: the summary is read as one text
