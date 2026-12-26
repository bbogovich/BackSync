---
id: A-RUN-1
title: Scheduler
status: active
version: 0.2.0
rev: 0
page: ARCH.1
slot: elements
order: 60
level: component
realizes: [F-RUN-1, F-RUN-2, F-RUN-3, F-BAK-2]
hash: c7e420e123ff
---

P1: provides: decide what runs next, and start, pause and stop it
U1: uses A-CORE-1 — runs
U2: uses A-CHK-1 — repeating checkpoints
U3: uses A-PLACE-1 — arrivals and departures
U4: uses A-SCAN-1 — change hints
K1: It MUST take the time from an injected clock
