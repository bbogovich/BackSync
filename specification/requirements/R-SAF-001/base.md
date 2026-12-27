---
id: R-SAF-001
title: Two versions of a file
status: active
version: 0.2.0
rev: 0
page: REQ.SAF
slot: reqs
order: 50
source: [F-RUN-3.AC3, F-SAF-1.C1, F-SAF-1.C2, F-SAF-1.C3, F-SAF-1.AC1, F-SAF-1.AC2, F-SAF-1.AC3, F-SAF-1.AC4]
constrained_by: [A-CORE-1, M-QUE-1]
design: [DLG-SAFE-01.E2, DLG-SAFE-01.E3, DLG-SAFE-01.E4, DLG-SAFE-01.E5, DLG-SAFE-01.E6, DLG-SAFE-01.E7, DLG-SAFE-01.S1, DLG-SAFE-01.S2, DLG-SAFE-01.S3, UXR-GEN-004]
requires: [R-SYN-001, R-CPY-002]
hash: b2dfb38b21e6
---

C1: While a question about a file is open, no component MUST change that file on either side.
C2: A-CORE-1 MUST go on with all other files.
C3: A-STORE-1 MUST keep open questions over a restart.
C4: On an answer, A-CORE-1 MUST put the chosen version on both sides and set the other aside; for "both", it MUST name the second side's version as in R-SYN-002.C7 and copy both.
C5: When a side has changed since the question was shown, A-CORE-1 MUST NOT carry out the answer, and MUST ask again with the new state.
C6: A-CORE-1 MUST keep an answer given while a side is away, and carry it out when both are present, subject to C5.
C7: A-CORE-1 MUST withdraw a question when both sides have become equal.
C8: A-UI-1 MUST NOT mark either version as recommended.
V1: No sequence of runs without an answer changes either version.
<!-- file: TC-1.md -->
---
id: TC-1
title: Waiting
verifies: [C1, C2, C3, C7]
---

Given one file changed on both sides and 20 others changed on one, then the 20 are copied, the file is untouched on both sides over 5 more runs and a restart, and the question is still open.
When the user makes both equal by hand, then the question is gone.
<!-- file: TC-2.md -->
---
id: TC-2
title: Answers
verifies: [C4, C5, C6]
---

For "first", "second", "both" and "delete", both sides hold the expected files and the rest is set aside.
Given a version that changed after the question was shown, then the answer is not carried out and the question shows the new state.
Given an answer while the NAS is away, then it is carried out on its return.
<!-- file: TC-3.md -->
---
id: TC-3
title: Nothing recommended
verifies: [C8]
---

The dialog's model gives both versions the same emphasis, and no button is the default.
<!-- file: prose.md -->
**Requirement.** The file waits, everything else goes on, and the answer counts only for the versions the user saw.

**Rationale.** Rare, but the one case where the app could destroy work by being clever.

**Verification.** Core tests; view-model tests for the dialog.
