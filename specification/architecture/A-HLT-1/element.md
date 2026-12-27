---
id: A-HLT-1
title: Status and history
status: active
version: 0.4.31
rev: 1
page: ARCH.1
slot: elements
order: 70
level: component
realizes: [F-HLT-1, F-HLT-2]
hash: dc8651085ccf
refs: [A-CHK-1, A-COPY-1, A-RUN-1, A-STORE-1]
---

P1: provides: the status of each task and drive, and the overall status
P2: provides: history entries, their search and the drive check
U1: uses A-STORE-1 — run results, and how far each check is
U2: uses A-RUN-1 — a turn for a check and for copying again, and when to give way
U3: uses A-COPY-1 — reading, comparing, setting aside and copying a file
U4: uses A-CHK-1 — the list of a checkpoint
K1: A status MUST be computed from stored results and the clock, never set directly
