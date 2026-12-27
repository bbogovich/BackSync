---
id: R-RUN-003
title: Show me first
status: active
version: 0.2.0
rev: 0
page: REQ.RUN
slot: reqs
order: 100
source: [F-RUN-2.C3, F-RUN-2.AC2]
constrained_by: [A-CORE-1]
design: [DLG-TASK-01.E1, DLG-TASK-01.E2, DLG-TASK-01.E3, DLG-TASK-01.S2, DLG-TASK-01.S3]
requires: [R-SYN-001, R-BAK-001]
hash: 8a494e90f34e
pins: [specification@0.4.24]
---

C1: A-CORE-1 MUST make a preview with the same planner as a run, and MUST NOT write to any place or change the baseline.
C2: A-UI-1 MUST show the number of files to be copied, replaced, removed, asked about and skipped, and the list.
C3: A run started from a preview MUST scan and plan again.
V1: A preview followed at once by a run gives the same actions.
<!-- file: TC-1.md -->
---
id: TC-1
title: The same plan
verifies: [C1, C2, C3]
---

For 1,000 random cases, the preview's actions equal those of the run that follows, and the preview itself writes nothing.
Given a file added after the preview, then the run copies it too.
<!-- file: prose.md -->
**Requirement.** The preview is the real plan, only not carried out.

**Rationale.** A separate estimate would sooner or later differ from what happens.

**Verification.** Core test over random cases.
