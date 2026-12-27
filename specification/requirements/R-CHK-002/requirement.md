---
id: R-CHK-002
title: Repeating checkpoints
status: active
version: 0.2.0
rev: 0
page: REQ.CHK
slot: reqs
order: 20
source: [F-CHK-1.C2]
constrained_by: [A-RUN-1]
design: [DLG-SETUP-03.E2, SCR-HOME-01.I2]
requires: [R-CHK-001]
hash: e8462b55d488
pins: [specification@0.4.24]
---

C1: A-RUN-1 MUST save a checkpoint when the user asks and its places are present.
C2: For a repeating task, A-RUN-1 MUST save one when a week, a month or three months have passed since the last finished one and both places are present.
C3: A-RUN-1 MUST save one checkpoint, not several, when more than one period has passed.
C4: A-RUN-1 MUST save a checkpoint only after waiting "same" and backup runs that involve its original have ended.
V1: A laptop switched off for three months saves one checkpoint on return.
