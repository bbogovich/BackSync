---
id: A-CORE-1
title: Sync engine
status: active
version: 0.2.0
rev: 0
page: ARCH.1
slot: elements
order: 10
level: component
realizes: [F-MIR-1, F-MIR-2, F-BAK-1, F-SAF-2]
hash: 57db7e6a633e
---

P1: provides: plan — the list of actions for one link, from two scans and the baseline
P2: provides: run — a plan carried out, with progress, pause, stop and a result
P3: provides: preview — a plan that is never carried out
U1: uses A-SCAN-1 — the state of each side
U2: uses A-COPY-1 — every change to a file
U3: uses A-STORE-1 — baselines, questions and results
U4: uses A-PLACE-1 — whether both places are present
K1: Planning MUST be a pure function of two scans, the baseline and the task's settings, with no access to files or the clock
K2: It MUST NOT reference Windows or user-interface assemblies
<!-- file: prose.md -->
The heart of the app. Because planning only computes, thousands of cases can be tested in seconds.
