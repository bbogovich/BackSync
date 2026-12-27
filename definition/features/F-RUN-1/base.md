---
id: F-RUN-1
title: Work quietly in the background
status: active
version: 0.2.0
rev: 0
page: FEAT.RUN
slot: features
order: 100
requires: [F-PLC-3]
source: [SRC-1]
hash: 5be72fa2e7df
---

G1: Protection goes on without the user thinking about it.
C1: BackSync starts with Windows and lives beside the clock.
C2: Automatic tasks react to changes on both sides while everything is connected.
C3: It speaks up only when it needs an answer, when something is wrong, or when a drive is finished.
AC1: Closing the window leaves BackSync working; ending it completely is a separate, explicit choice (UC-1).
AC2: A file saved on the laptop reaches a connected destination within one minute, unless larger work is ahead of it (UC-1).
AC3: The icon beside the clock shows whether all is well, work is going on, or an answer is needed (UC-1).
AC4: With nothing to do, BackSync uses less than 1% of the processor on average (UC-1).
<!-- file: prose.md -->
**Problem.** A backup that depends on remembering is a backup that stops.

**Change.** Set it up once and see it only when it matters.
<!-- file: usecases/UC-1.md -->
---
id: UC-1
title: Forget about it
---

**Actor:** the user.

**Precondition:** at least one automatic task.

**Goal:** be protected while doing other things.

**Outcome:** folders are kept up to date without attention.
