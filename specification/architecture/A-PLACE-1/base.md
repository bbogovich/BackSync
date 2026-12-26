---
id: A-PLACE-1
title: Place registry
status: active
version: 0.2.0
rev: 0
page: ARCH.1
slot: elements
order: 50
level: component
realizes: [F-PLC-1, F-PLC-2, F-PLC-3]
hash: ac51e5793938
---

P1: provides: resolve — from a place to its present path, or "away"
P2: provides: events — arrived, left, unsure, locked, sign-in needed
U1: uses A-WIN-1 — connected partitions, device notices and network probes
U2: uses A-STORE-1 — known places and drives
K1: No other component MUST be given a path that this component has not resolved for the current run
<!-- file: prose.md -->
Drive letters end here.
