---
id: A-HLT-1
title: Status and history
status: active
version: 0.2.0
rev: 0
page: ARCH.1
slot: elements
order: 70
level: component
realizes: [F-HLT-1, F-HLT-2]
hash: 407e74e9f74d
---

P1: provides: the status of each task and drive, and the overall status
P2: provides: history entries, their search and the drive check
U1: uses A-STORE-1 — run results
K1: A status MUST be computed from stored results and the clock, never set directly
<!-- file: prose.md -->
Status is worked out each time, so that it cannot stay green by accident.
