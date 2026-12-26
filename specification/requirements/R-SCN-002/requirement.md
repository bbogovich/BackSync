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
