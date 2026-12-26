---
id: A-CHK-1
title: Checkpoints and restore
status: active
version: 0.2.0
rev: 0
page: ARCH.1
slot: elements
order: 40
level: component
realizes: [F-CHK-1, F-RST-1]
hash: a8ee772c1278
---

P1: provides: save, list, compare and delete checkpoints
P2: provides: restore — from a checkpoint, a live backup or the set-aside store
U1: uses A-SCAN-1 — the present state
U2: uses A-COPY-1 — all copying
K1: It MUST NOT change a finished checkpoint, except to delete it as a whole at the user's request
