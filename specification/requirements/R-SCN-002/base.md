---
id: R-SCN-002
title: When to look again
status: active
version: 0.2.0
rev: 0
page: REQ.SCN
slot: reqs
order: 60
source: [F-RUN-1.C2, F-RUN-1.AC2, F-RUN-1.AC4, F-MIR-1.AC3, F-RUN-3.C2]
constrained_by: [A-SCAN-1, A-RUN-1]
requires: [R-SCN-001, R-PLC-003]
hash: 941ebea0cfa4
---

C1: A-SCAN-1 MUST watch each present folder of an automatic task whose changes matter: the original of a backup, and both folders of a "same" task.
C2: A-RUN-1 MUST handle a hinted path once its size and time have been unchanged for 5 seconds.
C3: A-RUN-1 MUST run a full scan of a link when it is created, when one of its places arrives, when BackSync starts, after sleep, and after a watcher reports an error or lost notices.
C4: A-RUN-1 MUST run a full scan of a link with a network place every 15 minutes, or every ten times the duration of the last scan when that is longer.
C5: A-RUN-1 MUST run a full scan of every other link every 6 hours.
C6: A-SCAN-1 MUST start a watcher again that has stopped, after the full scan has begun.
V1: With all notices suppressed, every change still arrives after the next full scan.
<!-- file: TC-1.md -->
---
id: TC-1
title: Settling
verifies: [C2]
---

Given a file that grows every 2 seconds for 20 seconds, then it is copied once, 5 seconds after the last change.
<!-- file: TC-2.md -->
---
id: TC-2
title: Lost notices
verifies: [C1, C3, C6]
---

Given a watcher that reports an overflow, then a full scan runs, and the watcher is running afterwards.
For a backup, the original has a watcher and the destination has none; for a "same" task both have one.
Each event in C3 leads to exactly one full scan per link.
<!-- file: TC-3.md -->
---
id: TC-3
title: Intervals
verifies: [C4, C5]
---

Given a scan of the NAS that takes 30 seconds, then the next starts after 15 minutes; given one of 4 minutes, then after 40 minutes.
Given a link between two internal folders, then after 6 hours.
<!-- file: prose.md -->
**Requirement.** Notices give speed: a saved file is on its way after five quiet seconds. Full scans give certainty: they find what notices missed.

**Rationale.** Windows may drop notices when many arrive at once, and a NAS may not send any. The interval grows with the duration of a scan, so that an old NAS is busy with scans less than a tenth of the time.

**Verification.** Core tests with a fake clock and fake notices.
