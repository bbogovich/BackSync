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
<!-- file: TC-1.md -->
---
id: TC-1
title: Limits
verifies: [C1, C2, C3]
---

In a folder of 100 files, removing 24 is not held and 25 is; in one of 40, removing 19 is not held and 20 is; in one of 5, removing all is held.
Given 100 files of which 5 are replaced every 5 minutes, then the run that reaches 25 is held.
<!-- file: TC-2.md -->
---
id: TC-2
title: Held and answered
verifies: [C4, C6, C7]
---

Given a held run, then neither side changes.
On "putBack", then the original has its files again and the next run plans nothing.
On "proceed" after 50 further files have disappeared from 100, then the question is asked again.
<!-- file: TC-3.md -->
---
id: TC-3
title: Shown and withdrawn
verifies: [C5, C8]
---

The question names 340 of 500 files, three folders and the laptop.
When the files are back after a while, then the question is withdrawn within an hour.
<!-- file: prose.md -->
**Requirement.** Both limits must be reached: 20 files *and* a quarter of the folder. An empty side is always held.

**Rationale.** An encrypting virus or a failing disk changes files in many small steps, so an hour is looked at together. "Put them back" is the only case in which a backup's original is written to, and only because the user asked for it.

**Verification.** Core tests at and around the limits.
