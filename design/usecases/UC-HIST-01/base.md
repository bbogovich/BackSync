---
id: UC-HIST-01
title: Look something up and check a backup
status: active
version: 0.1.0
rev: 0
maturity: draft
area: HIST
order: 210
persona: all
serves: [F-HLT-2]
realizes: [F-HLT-2.UC-1, F-HLT-2.UC-2]
satisfies: [F-HLT-2.AC1, F-HLT-2.AC2]
screens: [SCR-HIST-01, SCR-PLACE-01]
hash: 4c427947725d
pins: [definition@0.2.0]
---

G1: Find out what happened, or that a drive can be trusted.
P1: BackSync has been running.
T1: The user opens "History", or clicks "Check this drive" on SCR-PLACE-01.
S1: On SCR-HIST-01 the user types part of a file name.
S2: The entries for that file are listed with date, task and what was done.
S3: For a check, BackSync reads every file on the drive and reports on SCR-HIST-01.
X1: S3 — files are damaged → they are listed, and "Copy them again" replaces them from the original
O1: The answer is on the screen.
<!-- file: prose.md -->
A check reads the whole drive and can take hours; it can be stopped and continued.
