---
id: F-RUN-2
title: Run a task when I say so
status: active
version: 0.2.0
rev: 0
page: FEAT.RUN
slot: features
order: 110
requires: [F-MIR-1, F-BAK-1]
source: [SRC-1]
hash: 68619f9e21da
---

G1: The user decides when, for tasks that should not run by themselves.
C1: Every task is either automatic or runs only on request, and this can be changed at any time.
C2: Any task can also be started, paused and stopped by hand.
C3: Before a task is run by hand, the user can look at what it would do.
AC1: A task set to run on request copies nothing until it is started (UC-1).
AC2: The preview lists the files to be copied, replaced and removed, and changes nothing (UC-1).
AC3: Stopping a running task leaves both sides usable, and the next run continues from there (UC-1).
<!-- file: prose.md -->
**Problem.** Some copying is better done at a chosen moment.

**Change.** Automatic or by hand is a simple switch on each task, and "show me first" is always available.
<!-- file: usecases/UC-1.md -->
---
id: UC-1
title: Update by hand
---

**Actor:** the user.

**Precondition:** a task exists and its places are connected.

**Goal:** run it now, knowing what will happen.

**Outcome:** the task has run once.
