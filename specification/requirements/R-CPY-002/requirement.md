---
id: R-CPY-002
title: Setting files aside
status: active
version: 0.2.0
rev: 0
page: REQ.CPY
slot: reqs
order: 110
source: [F-SAF-3.C1, F-SAF-3.C2, F-SAF-3.AC1, F-SAF-3.AC2, F-SAF-3.AC3, F-MIR-1.C4, F-SAF-1.AC3]
constrained_by: [A-COPY-1]
design: [DLG-SETUP-03.E4, SCR-SET-01.E2]
requires: [R-CPY-001]
hash: b0a94ee4ca30
---

C1: A-COPY-1 MUST move each file it is about to replace or remove to `.backsync/removed/<date and time of the run>/<path>` of the same place, before it does so.
C2: A-COPY-1 MUST store with each set-aside file the time, the task and the reason.
C3: A-COPY-1 MUST delete set-aside files older than the task's keepDays once a day while the place is present.
C4: With keepDays 0, A-COPY-1 MUST remove and replace directly, and A-UI-1 MUST warn when this is chosen.
C5: When a drive lacks room, A-COPY-1 MUST NOT delete set-aside files before their time, and MUST offer this to the user.
C6: Bringing a file back MUST put it at its old path and set aside a present file of that name.
V1: No code path removes a user's file without passing through this requirement or keepDays 0.
