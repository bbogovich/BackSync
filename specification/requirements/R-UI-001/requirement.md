---
id: R-UI-001
title: Setting up a task
status: active
version: 0.4.21
rev: 3
page: REQ.UI
slot: reqs
order: 140
source: [F-SET-1.C1, F-SET-1.C2, F-SET-1.C3, F-SET-1.AC1, F-SET-1.AC3, F-SET-1.AC4]
constrained_by: [A-UI-1]
design: [DLG-SETUP-01, DLG-SETUP-02, DLG-SETUP-03, DLG-SETUP-04, DLG-SETUP-05, UXR-GEN-001, UXR-GEN-005]
requires: [R-PLC-001, R-SAF-003, R-SYN-002, R-CPY-003]
hash: 504b059e9bb6
refs: [A-UI-1, R-SYN-002]
---

C1: A-UI-1 MUST lead through purpose, folders, time and summary, in this order, with Back at each step after the first and nothing written to the user's folders before "Start".
C2: A-UI-1 MUST show the comparison of R-SYN-002 when both folders of a "same" task contain files, after the folders and before the time.
C3: A-UI-1 MUST make the summary from the chosen settings, with the sentences on deleted files and on what BackSync will never do.
C4: A-UI-1 MUST NOT enable Next while a folder is refused, does not fit or cannot hold the largest file.
C5: "Help me choose" MUST lead by at most three questions to one of the three purposes; until checkpoints can be saved, the answers that ask for one say so and name the backup as the closest: "Do you change files in both places?", "Do you want to be able to go back to an earlier date?", "Should the copy follow every change?".
C6: Cancel, and a start that is refused or fails, MUST leave no task and no marker behind. A name given to a drive is stored with "Start", and stays when that start fails later.
C7: "Choose…" MUST accept a typed or pasted network path, and MUST offer the NAS by name once one of its folders has been used.
V1: Each scenario of SRC-1 can be set up with the steps of its tutorial.
