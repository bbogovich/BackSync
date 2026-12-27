---
id: DLG-SETUP-05
title: "Add a task: summary"
status: active
version: 0.3.19
rev: 3
maturity: draft
area: SETUP
order: 60
kind: dialog
over: [SCR-HOME-01]
serves: [F-SET-1, F-CHK-1 (S1)]
satisfies: [F-SET-1.AC3, F-CHK-1.AC3]
w: 754
h: 466
hash: 8e274b048120
pins: [definition@0.4.2]
refs: [DLG-SETUP-02, DLG-SETUP-03, DLG-SETUP-04, SCR-HOME-01]
---

E1: What BackSync will do | the answers given | two to four full sentences with the friendly names: what is copied where and when, for an automatic task that a place which is not connected is brought up to date the next time it is, and the answer of DLG-SETUP-04
E2: What happens to deleted files | the purpose | one sentence
E3: What BackSync will never do | the purpose | one sentence that starts with "BackSync will never"
E4: The first run | the comparison or the size | number of files and size; the time left is shown on SCR-HOME-01 once copying has begun
S1: state checkpoint: only once checkpoints can be saved → "Each checkpoint needs the full 212 GB"
S2: state not started: the task could not be set up although no folder is to blame → "BackSync could not set up “Family photos”. Try again.", and nothing was created
I1: entry: Next on DLG-SETUP-03
I2: "Start" creates the task and starts it when it is automatic; the dialog closes and the task appears on SCR-HOME-01
I3: "Start" that is refused, because something changed since the folders were looked at → back to DLG-SETUP-02 with the reason at the folder it concerns; nothing was created
A1: the summary is read as one text
