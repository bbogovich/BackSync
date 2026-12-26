---
id: A-PLACE-1
title: Place registry
status: active
version: 0.4.11
rev: 3
page: ARCH.1
slot: elements
order: 50
level: component
realizes: [F-PLC-1, F-PLC-2, F-PLC-3]
hash: da0a14730018
refs: [A-COPY-1, A-STORE-1, A-WIN-1, SCR-PLACE-01]
---

P1: provides: resolve — from a place to its present path, or "away"
P2: provides: one event when the state of a place changes — present, away, locked, sign-in needed, blocked by Windows, unsure — and the last known state of each place without a new look
P4: provides: the known drives and network places with their state, for SCR-PLACE-01
P3: provides: drives — set a drive up, the open questions about connected drives, and the answers to them
U1: uses A-WIN-1 — connected partitions, device notices and network probes
U2: uses A-STORE-1 — known places and drives
U3: uses A-COPY-1 — writing the marker, and trying whether a folder can be written to
K1: No other component MUST be given a path that this component has not resolved for the current run
