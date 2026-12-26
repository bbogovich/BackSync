---
id: R-HLT-001
title: Status and lateness
status: active
version: 0.2.0
rev: 0
page: REQ.HLT
slot: reqs
order: 110
source: [F-HLT-1.C1, F-HLT-1.C2, F-HLT-1.C3, F-HLT-1.AC1, F-HLT-1.AC2, F-HLT-1.AC3, F-HLT-1.AC4]
constrained_by: [A-HLT-1, M-LNK-1, M-RUN-1]
design: [ST-1, SCR-HOME-01.E1, SCR-HOME-01.E3, SCR-HOME-01.S2, SCR-HOME-01.S4, SCR-TASK-01.E1, SCR-TASK-01.E5]
requires: [R-SYN-003]
hash: c52aa683f918
---

C1: A-HLT-1 MUST work out the status of each link from its last run, its last success, open questions, the presence of its places and the clock, as ST-1 says.
C2: A run MUST count as a success only when it followed a full scan of both sides, reached its end, and left no file skipped or in question.
C3: A link MUST be late when its last success, or its creation when there was none, is longer ago than remindDays, and in trouble at twice that time.
C4: The overall status MUST be the most serious status of any link that is not paused.
C5: A-HLT-1 MUST work out the status at least once an hour, and after start and sleep.
C6: A-UI-1 MUST notify the user of a late link once a day while it is late, naming the folder, the drive, the age and the next step.
C7: Files that BackSync leaves out on purpose by a pattern MUST NOT count as skipped; online-only files, names that are not allowed and files in use MUST.
V1: With all runs disabled, the status of a green link turns to late by itself.
<!-- file: TC-1.md -->
---
id: TC-1
title: Every status
verifies: [C1, C2, C7]
---

For each status in ST-1 there is one arrangement that gives it, and for each pair that can occur together the order in ST-1.V1 holds.
A run with one file in use is not a success; one with an ignored Thumbs.db is.
<!-- file: TC-2.md -->
---
id: TC-2
title: Ageing
verifies: [C3, C4, C5]
---

Given a success and no further runs, then the link is late after 7 days and in trouble after 14, without any event but the clock.
Given a link that never ran, then it is "No backup yet", and in trouble after 14 days.
<!-- file: TC-3.md -->
---
id: TC-3
title: Telling
verifies: [C6]
---

Given a link that is late for 3 days, then there are 3 notifications, each with folder, drive, age and next step.
<!-- file: prose.md -->
**Requirement.** Status comes from dates and results and is worked out anew each time. If the copying stops for any reason at all, the status ages and turns by itself.

**Rationale.** This is the lesson of the NAS. A success that is merely assumed is worse than an honest warning.

A file that is always in use, such as a mail archive, keeps a task from being fully successful. The user can close the program or leave the file out by name.

**Verification.** Core tests with a fake clock.
