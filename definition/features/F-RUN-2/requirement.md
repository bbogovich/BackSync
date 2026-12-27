---
id: F-RUN-2
title: Run a task when I say so
status: active
version: 0.4.2
rev: 1
page: FEAT.RUN
slot: features
order: 110
requires: [F-MIR-1, F-BAK-1]
source: [SRC-1]
hash: 54c0b4689129
refs: [UC-1]
---

G1: The user decides when, for tasks that should not run by themselves.
C1: Every task is either automatic or runs only on request, and this can be changed at any time.
C2: Any task can also be started, paused and stopped by hand, and all runs that nobody asked for can be paused together.
C3: Before a task is run by hand, the user can look at what it would do.
AC1: A task set to run on request copies nothing until it is started (UC-1).
AC2: The preview lists the files to be copied, replaced and removed, and changes nothing (UC-1).
AC3: Stopping a running task leaves both sides usable, and the next run continues from there (UC-1).
AC4: A pause of one task or of everything holds its automatic runs until it is ended, also after a restart, while runs the user starts still happen; after 24 hours of pausing everything BackSync reminds the user once (UC-1).
