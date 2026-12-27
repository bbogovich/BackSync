---
id: DLG-TASK-01
title: Show me first
status: active
version: 0.3.27
rev: 1
maturity: draft
area: TASK
order: 80
kind: dialog
over: [SCR-TASK-01]
serves: [F-RUN-2]
satisfies: [F-RUN-2.AC2]
w: 754
h: 448
hash: db9d66641c5d
pins: [definition@0.4.3]
refs: [SCR-TASK-01]
---

E1: Counts | the comparison | "12 files will be copied (48 MB) · 3 replaced (2 MB) · 1 removed (4 MB)", then how many are asked about, compared and left as they are; a kind without files is not named; under it the room that the copies need at most; a task with several drives has this for each folder, under its name
E2: List | the comparison | what would happen, file, and where, or why it is left as it is; "Show" filters it by what would happen, with the number of each; it includes the folders that are made or removed and the dates that are corrected
E3: Do this now | — | runs the task as "Update now" does and closes the dialog; it answers no question
S1: state comparing: → progress and Stop; while something else uses a folder it says that it waits; after Stop it says that not everything is known, and there is no list to run from
S2: state nothing to do: → "Both sides already agree"; E3 is hidden; when files are left as they are and nothing else would happen, "Nothing would be changed." with the list, and E3 is hidden too
S3: state changed meanwhile: files changed while the dialog was open → the run follows the new state, and the history shows what was done; the dialog says before that "Do this now" looks again
S4: state asks first: the run would ask before it changes anything, about the first match or a large change → the question in one sentence, that nothing is changed before the answer, and the files concerned as "Ask about"; nothing is listed as if it would be done
S5: state not known: new files of the same size on both sides are read only by the run → they are listed as "Compare", and a sentence says that it asks when they are not equal
S6: state cannot be done: a folder is away, or the drive has too little room → which one, how much is missing, and what to do
I1: entry: "Show me first" on SCR-TASK-01
I2: Close changes nothing
A1: each row is read as a sentence, "Copy Holiday.mp4 to Home drive"
