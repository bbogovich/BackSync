---
id: R-RUN-002
title: What runs and when
status: active
version: 0.2.0
rev: 0
page: REQ.RUN
slot: reqs
order: 90
source: [F-RUN-2.C1, F-RUN-2.C2, F-RUN-2.AC1, F-RUN-3.C1, F-RUN-3.C3, F-RUN-3.AC1, F-RUN-3.AC2, F-RUN-3.AC4, F-PLC-3.C2]
constrained_by: [A-RUN-1]
design: [DLG-SETUP-03.E1, SCR-TASK-01.E3, SCR-HOME-01.E4, SCR-HOME-01.E6, SCR-HOME-01.S3, SCR-HOME-01.S5]
requires: [R-SCN-002, R-SYN-003, R-BAK-001]
hash: 5835223aa866
---

C1: A-RUN-1 MUST start automatic links by itself, and links on request only when the user asks.
C2: When several links are waiting, A-RUN-1 MUST run "same" links first, then backups, then checkpoints.
C3: A-RUN-1 MUST NOT run two links at the same time that share a drive or a network place, and MAY run others together.
C4: A-RUN-1 MUST start the first full scan within 10 seconds of a place's arrival.
C5: A run started by the user MUST go before waiting automatic ones, without interrupting a run in progress.
C6: "Pause" MUST hold automatic starts until it is ended, also over a restart, and MUST remind the user after 24 hours.
C7: A-RUN-1 MUST report progress at least once a second, with files and bytes done and to do.
C8: A-RUN-1 MUST keep the computer from going to sleep by itself during a run when it is on mains power.
V1: After a trip the backup drive holds the versions that the "same" run produced.
<!-- file: TC-1.md -->
---
id: TC-1
title: Coming home
verifies: [C1, C2, C4]
---

Given a "same" link, a backup, a checkpoint that is due and one link on request, when the NAS and the drive arrive, then the first three run in that order, starting within 10 seconds, and the last does not run.
<!-- file: TC-2.md -->
---
id: TC-2
title: Sharing and going first
verifies: [C3, C5]
---

Given two backups to one drive and one to another, then the first two run one after the other, and the third beside them.
Given a run started by the user, then it follows the present run directly.
<!-- file: TC-3.md -->
---
id: TC-3
title: Pause, progress and sleep
verifies: [C6, C7, C8]
---

Given a pause and a restart, then nothing starts, and there is one reminder after 24 hours.
Given a run of 60 seconds, then there are at least 60 progress reports, and the sleep block is set on mains power only and released at the end.
<!-- file: prose.md -->
**Requirement.** First agree, then back up, then freeze.

**Rationale.** If the backup ran first, it would hold files that change a minute later. Two runs on one drive would only slow each other.

**Verification.** Core tests with fake runs and a fake clock.
