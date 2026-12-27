---
id: F-HLT-1
title: Know that I am protected
status: active
version: 0.4.2
rev: 1
page: FEAT.HLT
slot: features
order: 160
requires: [F-BAK-1]
source: [SRC-1]
hash: 123cd0457723
refs: [UC-1]
---

G1: A backup can never again stop for four years without anyone noticing.
C1: Each task and each drive shows when it last finished successfully.
C2: When that is longer ago than the reminder time, BackSync says so, once a day, until it is solved.
C3: "Up to date" is said only after a complete check; skipped files are named.
AC1: A backup drive not brought up to date within its reminder time, 7 days unless changed, turns the overall status to a warning, and after twice that time to a problem (UC-1).
AC2: The warning says which folder, which drive, how long ago, and what to do (UC-1).
AC3: A run that skipped files never counts as fully successful, and its skipped files and reasons can be read (UC-1).
AC4: A backup that has never finished is shown as "no backup yet", never as in order (UC-1).
