---
id: DLG-SAFE-02
title: An unusually large change
status: active
version: 0.3.19
rev: 2
maturity: draft
area: SAFE
order: 130
kind: dialog
over: [SCR-HOME-01]
serves: [F-SAF-2]
satisfies: [F-SAF-2.AC1, F-SAF-2.AC2]
w: 754
h: 426
hash: feb8a7d72e7a
pins: [definition@0.4.2]
refs: [SCR-HOME-01]
---

E1: What happened | the held run | "340 of 500 files are gone from “C:\Users\Anna\Family photos”.", then that the backup still has them and was not changed
E2: Examples | the held run | the folders concerned with their numbers, the most files first; the first five, then "Show all 13 folders"; files directly in the chosen folder are "Not in a folder"
E3: Go ahead | — | "Remove 340 files from the backup"
E4: Put them back | — | copies the files from the backup to where they are missing or changed
E5: Leave everything as it is | — | default; the task keeps waiting
E6: What else to know | the held run | that removed and replaced files are kept for the task's number of days and where, or that they are not kept and cannot be brought back; in S4 also what cannot be put back here
S1: state many changed: files were changed, alone or besides others that are gone → "340 of 500 files were changed in “…”.", and "If you did not do this, do not go ahead and have the computer checked."; E3 reads "Replace 340 files in the backup"
S2: state original empty: → "“C:\Users\Anna\Family photos” is empty. BackSync has stopped to make sure this is intended."
S3: state gone and changed: both at once → E1 has both numbers, and E3 reads "Remove 300 and replace 40 files in the backup"
S4: state earlier changes: runs of the last hour had removed or replaced other files already → E6 says how many, that "Put them back" does not bring them back, and where they are
I1: entry: the notification, or "See what changed…" on SCR-HOME-01
I2: after "Put them back" the task continues normally; when a file could not be put back, SCR-HOME-01 says so and the task keeps waiting
I3: E3 starts the run; when more has changed meanwhile, it can ask again
I4: an answer that is given during a run waits for its end
A1: the default button is the one that changes nothing; it has the focus at the start, and Esc does the same
