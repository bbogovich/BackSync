---
id: F-HLT-1
title: Know that I am protected
status: active
version: 0.2.0
rev: 0
page: FEAT.HLT
slot: features
order: 160
requires: [F-BAK-1]
source: [SRC-1]
hash: 07e89d77913b
---

G1: A backup can never again stop for four years without anyone noticing.
C1: Each task and each drive shows when it last finished successfully.
C2: When that is longer ago than the reminder time, BackSync says so, again and again, until it is solved.
C3: "Up to date" is said only after a complete check; skipped files are named.
AC1: A backup drive not brought up to date within its reminder time, 7 days unless changed, turns the overall status to a warning (UC-1).
AC2: The warning says which folder, which drive, how long ago, and what to do (UC-1).
AC3: A run that skipped files never counts as fully successful, and its skipped files and reasons can be read (UC-1).
AC4: A backup that has never finished is shown as "no backup yet", never as in order (UC-1).
<!-- file: prose.md -->
**Problem.** The NAS's own backup was set to run every night and had not run for nearly four years. It failed silently, which is the worst way for a backup to fail.

**Change.** Silence never means success. BackSync measures the time since the last finished, checked run and gets louder as it grows.
<!-- file: usecases/UC-1.md -->
---
id: UC-1
title: See at a glance whether all is well
---

**Actor:** the user.

**Precondition:** at least one task.

**Goal:** know whether the files are safe today.

**Outcome:** a clear yes, or a clear next step.
