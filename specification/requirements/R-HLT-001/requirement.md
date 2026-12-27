---
id: R-HLT-001
title: Status and lateness
status: active
version: 0.4.27
rev: 4
page: REQ.HLT
slot: reqs
order: 110
source: [F-HLT-1.C1, F-HLT-1.C2, F-HLT-1.C3, F-HLT-1.AC1, F-HLT-1.AC2, F-HLT-1.AC3, F-HLT-1.AC4]
constrained_by: [A-HLT-1, M-LNK-1, M-RUN-1]
design: [ST-1, SCR-HOME-01.E1, SCR-HOME-01.E3, SCR-HOME-01.S2, SCR-HOME-01.S4, SCR-HOME-01.S12, SCR-HOME-02.E3, SCR-TASK-01.E1, SCR-TASK-01.E5]
requires: [R-SYN-003]
hash: dd7b2cc400f0
refs: [A-HLT-1, A-UI-1]
pins: [specification@0.4.24]
---

C1: A-HLT-1 MUST work out the status of each link from its last run, its last success, open questions, the presence of its places and the clock, as ST-1 says.
C2: A run MUST count as a success only when it followed a full scan of both sides, reached its end, and left no file skipped or in question; a finished checkpoint counts also when it lacks files.
C3: A link MUST be late when its last success, or its creation when there was none, is longer ago than remindDays, and in trouble at twice that time; the link of a checkpoint that is saved only on request has no remindDays and is never late, and that of a repeating one has a week more than its period: 14, 38 or 99 days.
C4: The overall status MUST be the most serious status of any link that is not paused.
C5: A-HLT-1 MUST work out the status at least once an hour, and after start and sleep.
C6: A-UI-1 MUST notify the user of a late link once a day while it is late, naming the folder, the drive, the age and the next step.
C7: Files that BackSync leaves out on purpose by a pattern MUST NOT count as skipped; online-only files, names that are not allowed and files in use MUST.
C8: A run that is going on MUST NOT hide that its link is late, in trouble or without a backup.
C9: A-HLT-1 MUST go on working out the status while looking for a place does not come to an end.
C10: The time of the last notification MUST be stored, so that a restart does not repeat it within a day.
C11: A link whose facts cannot be read, or whose run ended with an unexpected error, MUST be shown as a problem.
V1: With all runs disabled, the status of a green link turns to late by itself.
