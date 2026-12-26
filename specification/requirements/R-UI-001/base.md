---
id: R-UI-001
title: Setting up a task
status: active
version: 0.2.0
rev: 0
page: REQ.UI
slot: reqs
order: 140
source: [F-SET-1.C1, F-SET-1.C2, F-SET-1.C3, F-SET-1.AC1, F-SET-1.AC3, F-SET-1.AC4]
constrained_by: [A-UI-1]
design: [DLG-SETUP-01, DLG-SETUP-02, DLG-SETUP-03, DLG-SETUP-04, DLG-SETUP-05, UXR-GEN-001, UXR-GEN-005]
requires: [R-PLC-001, R-SAF-003, R-SYN-002, R-CPY-003]
hash: 1e720bbaa6d5
---

C1: A-UI-1 MUST lead through purpose, folders, time and summary, in this order, with Back at each step and nothing written to the user's folders before "Start", except the trial of R-CPY-003.C2.
C2: A-UI-1 MUST show the comparison of R-SYN-002 when both folders of a "same" task contain files.
C3: A-UI-1 MUST make the summary from the chosen settings, with the sentences on deleted files and on what BackSync will never do.
C4: A-UI-1 MUST NOT enable Next while a folder is refused, does not fit or cannot hold the largest file.
C5: "Help me choose" MUST lead by three questions to one of the three purposes: "Do you change files in both places?", "Do you want to be able to go back to an earlier date?", "Should the copy follow every change?".
C6: Cancel MUST leave no task and no marker behind.
V1: Each scenario of SRC-1 can be set up with the steps of its tutorial.
<!-- file: TC-1.md -->
---
id: TC-1
title: Three purposes
verifies: [C1, C2, C3, C5]
---

For each purpose, the steps come in order, the summary has all its sentences with the friendly names, and only a "same" task with two filled folders shows the comparison.
The three questions of "Help me choose" reach each purpose.
<!-- file: TC-2.md -->
---
id: TC-2
title: Refusal and cancel
verifies: [C4, C6]
---

Given a folder that does not fit, then Next is off and the missing amount is shown.
When the user cancels at each step, then no marker and no task is left.
<!-- file: TC-M1.md -->
---
id: TC-M1
title: The tutorials
verifies: [C1, C3]
---

A person who does not know the app follows tutorials 1 to 9 without help. Every step matches the screen.
<!-- file: prose.md -->
**Requirement.** Four short steps. The suggested answers are the right ones for most people.

**Rationale.** The purpose decides what happens to files, so it comes first and alone.

**Verification.** View-model tests for each purpose; the tutorials are the manual test.
