---
id: F-CHK-1
title: Save a checkpoint
status: active
version: 0.3.0
rev: 1
page: FEAT.CHK
slot: features
order: 80
requires: [F-PLC-1, F-PLC-3]
source: [SRC-1, SRC-2]
hash: 95f683c21af1
refs: [UC-1]
pins: [definition@0.4.2]
---

G1: Freeze a folder as it is at one moment, to go back to later.
C1: A checkpoint is a complete picture of a folder at a date and time and never changes afterwards.
C2: Checkpoints are saved on demand, or by a repeating reminder such as once a month when the drive is connected.
C3: Each checkpoint has its own copy of every file, so damage to one checkpoint cannot reach another.
C4: Only the user deletes checkpoints.
AC1: Changing or deleting the original afterwards changes nothing in the checkpoint (UC-1).
AC2: Every checkpoint opens in File Explorer as an ordinary folder with all of its files (UC-1).
AC3: The user is told beforehand how much room each checkpoint needs (UC-1).
AC4: A checkpoint that was interrupted is never shown as complete (UC-1).
AC5: When room runs out the user is told; no checkpoint is deleted to make room (UC-1).
