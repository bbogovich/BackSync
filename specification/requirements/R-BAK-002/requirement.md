---
id: R-BAK-002
title: Several destinations
status: active
version: 0.2.0
rev: 0
page: REQ.BAK
slot: reqs
order: 140
source: [F-BAK-2.C1, F-BAK-2.C2, F-BAK-2.C3, F-BAK-2.AC1, F-BAK-2.AC2, F-BAK-2.AC3, F-BAK-2.AC4]
constrained_by: [A-RUN-1, M-LNK-1]
design: [DLG-SETUP-02.E3, DLG-SETUP-03.E3, SCR-TASK-01.E2, SCR-TASK-01.E7]
requires: [R-BAK-001, R-PLC-002]
hash: 675342f404f8
---

C1: A-STORE-1 MUST keep a separate baseline, last success and reminder time for each destination.
C2: A-RUN-1 MUST run each present destination, and MUST NOT let an absent or failed one hold up the others.
C3: A destination that returns MUST be brought to the present state of the original, whatever was missed.
C4: Adding a destination MUST NOT change the state of the others.
C5: remindDays MUST start at 7, and at 45 when the drive is marked as kept somewhere else.
V1: Two destinations updated on alternate days each end equal to the original.
