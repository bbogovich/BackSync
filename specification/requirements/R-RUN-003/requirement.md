---
id: R-RUN-003
title: Show me first
status: active
version: 0.4.32
rev: 1
page: REQ.RUN
slot: reqs
order: 100
source: [F-RUN-2.C3, F-RUN-2.AC2]
constrained_by: [A-CORE-1]
design: [DLG-TASK-01.E1, DLG-TASK-01.E2, DLG-TASK-01.E3, DLG-TASK-01.S2, DLG-TASK-01.S3]
requires: [R-SYN-001, R-BAK-001]
hash: 3bac347dcaca
pins: [specification@0.4.24]
refs: [A-CORE-1, A-UI-1]
---

C1: A-CORE-1 MUST make a preview with the same planner as a run, and MUST NOT write to any place or change the baseline.
C2: A-UI-1 MUST show the number of files to be copied, replaced, removed, asked about and skipped, and the list.
C3: A run started from a preview MUST scan and plan again.
C4: What a run would ask before it changes anything MUST be shown as a question, and its files MUST NOT be counted as copied, replaced or removed. A preview, and a run started from it, MUST NOT count as an answer.
C5: After the first match a preview MUST NOT read the contents of files; what only the run can find out by reading MUST be shown as not known yet.
C6: A preview MUST give way to a run that waits for its folders or their drives, and end when a drive is to be unplugged or the user stops it.
V1: A preview followed at once by a run gives the same actions.
