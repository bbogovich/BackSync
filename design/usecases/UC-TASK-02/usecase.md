---
id: UC-TASK-02
title: Change or remove a task
status: active
version: 0.3.19
rev: 0
maturity: draft
area: TASK
persona: all
serves: [F-SET-1, F-BAK-2, F-SAF-3, F-RUN-2]
screens: [SCR-HOME-01, SCR-TASK-01, DLG-PLACE-01]
flow: FL-TASK-02
hash: 61416e051ff1
pins: [definition@0.4.3, design@0.3.19]
---

G1: A task does what the user wants now, or is no more.
P1: At least one task exists.
T1: The user opens the task on SCR-HOME-01.
S1: On SCR-TASK-01 the user clicks "Change" or "Rename".
S2: The user changes the name, when it runs, the reminder times or for how long removed files are kept.
S3: The user clicks "Save", and the changes apply together.
X1: S1 — a backup is to go to one more drive → "Add another drive"; a drive that is not known yet is named on DLG-PLACE-01
X2: S1 — the task is no longer wanted → "Remove this task…", confirmed in the page; the files on both sides stay
X3: S3 — the change cannot be saved → a sentence says that everything stays as it was
O1: The task runs as changed, or is gone from SCR-HOME-01 with no file of the user touched.
