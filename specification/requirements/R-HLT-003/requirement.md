---
id: R-HLT-003
title: Checking a drive
status: active
version: 0.3.0
rev: 1
page: REQ.HLT
slot: reqs
order: 130
source: [F-HLT-2.C2, F-HLT-2.AC2, F-HLT-2.AC3]
constrained_by: [A-HLT-1, A-CHK-1]
design: [SCR-PLACE-01.E4, SCR-HIST-01.E4]
requires: [R-CHK-001, R-HLT-002]
hash: 0c9ec1514b08
refs: [A-HLT-1, A-UI-1]
---

C1: A-HLT-1 MUST read every file of the live backups and checkpoints on a drive and compare its SHA-256 with the stored one.
C2: A-HLT-1 MUST show its progress in files and bytes, and the date of the last complete check.
C3: A-HLT-1 MUST report each file that is missing, unreadable or different, or the number of files that are fine.
C4: A check MUST be possible to stop, and MUST go on from there later, also after a restart.
C5: "Copy them again" MUST replace damaged files of a live backup from the original, when that is unchanged since; damaged files of a checkpoint MUST only be named.
C6: A-UI-1 MUST remind the user once when a drive has not been checked for 6 months.
C7: A check MUST give way to runs that need the drive.
C8: For a file of a live backup without a stored SHA-256, A-HLT-1 MUST compare the contents with the original when that is present and unchanged, and store the result.
V1: Changing one byte of a backed-up file on the drive, without changing its date, is found.
