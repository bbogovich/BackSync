---
id: UC-SETUP-01
title: Set up two folders to be the same
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SETUP
order: 90
persona: all
serves: [F-MIR-1, F-MIR-2, F-SET-1, F-PLC-1]
realizes: [F-SET-1.UC-1, F-MIR-2.UC-1, F-PLC-1.UC-1]
satisfies: [F-SET-1.AC3, F-MIR-2.AC2, F-MIR-2.AC3]
screens: [SCR-HOME-01, DLG-SETUP-01, DLG-SETUP-02, DLG-SETUP-03, DLG-SETUP-04, DLG-SETUP-05]
flow: FL-SETUP-01
hash: 8428092f92fa
pins: [definition@0.2.0]
---

G1: Two folders, on any two places, hold the same files from now on.
P1: Both folders can be reached now.
T1: The user clicks "Add a task" on SCR-HOME-01.
S1: On DLG-SETUP-01 the user chooses "Keep two folders the same".
S2: On DLG-SETUP-02 the user picks the first and the second folder.
S3: On DLG-SETUP-03 the user keeps "Automatically".
S4: BackSync compares the folders and shows the result on DLG-SETUP-04.
S5: The user says what to do with files that differ.
S6: The user reads the summary on DLG-SETUP-05 and clicks "Start".
X1: S2 — one folder is inside the other → the reason is shown and Next stays off
X2: S4 — one folder is empty → DLG-SETUP-04 is skipped
X3: S4 — not enough room → the missing amount is shown; the user picks another folder or frees space
O1: The folders are the same, the task is on Home, and every version that was not kept can be brought back for 30 days.
<!-- file: prose.md -->
The careful part is the comparison before the first copy. After that, the task needs no attention.
