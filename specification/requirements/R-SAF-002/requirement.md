---
id: R-SAF-002
title: Holding a large change
status: active
version: 0.2.0
rev: 0
page: REQ.SAF
slot: reqs
order: 60
source: [F-SAF-2.C1, F-SAF-2.C2, F-SAF-2.AC1, F-SAF-2.AC2, F-SAF-2.AC3]
constrained_by: [A-CORE-1, M-QUE-1, ADR-8]
design: [DLG-SAFE-02.E1, DLG-SAFE-02.E2, DLG-SAFE-02.E3, DLG-SAFE-02.E4, DLG-SAFE-02.E5, DLG-SAFE-02.S1, DLG-SAFE-02.S2]
requires: [R-SYN-003, R-BAK-001]
hash: 3be8704f8f9b
---

C1: A-CORE-1 MUST hold a run when it would remove or replace, on one side, at least 20 files that are at least 25% of the files in the baseline.
C2: A-CORE-1 MUST hold a run when one side is empty and the baseline holds at least one file.
C3: A-CORE-1 MUST add up removals and replacements over all runs of the last hour for C1.
C4: A held run MUST change nothing on either side.
C5: A-UI-1 MUST show the numbers, the folders concerned and the side on which the change arose.
C6: On "proceed", A-CORE-1 MUST plan again and go ahead when no more than 10% further files are concerned, and ask again otherwise.
C7: On "putBack", A-CORE-1 MUST copy the removed and replaced files from the other side to where the change arose, setting present versions aside.
C8: While a run is held, A-RUN-1 MUST look every hour whether the change is still there, and withdraw the question when it is not.
V1: Deleting 500 files one by one within an hour is held after a part of them.
