---
id: F-HLT-2
title: See what happened and check a backup
status: active
version: 0.2.0
rev: 0
page: FEAT.HLT
slot: features
order: 170
requires: [F-HLT-1]
source: [SRC-1]
hash: d7dd8377cc5b
pins: [definition@0.4.2]
---

G1: The user can find out what BackSync did, and prove that a backup is readable.
C1: Every run is recorded in plain sentences with its numbers and its problems.
C2: A backup can be checked by reading it again and comparing it with what was written.
AC1: The history answers "what happened to this file?" for the last 90 days (UC-1).
AC2: A check names every file that is missing, damaged or unreadable, or says that all are fine (UC-2).
AC3: A user who has not checked a backup for 6 months is reminded once (UC-2).
