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
