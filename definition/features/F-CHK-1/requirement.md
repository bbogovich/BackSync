---
id: F-CHK-1
title: Save a checkpoint
status: active
version: 0.2.0
rev: 0
page: FEAT.CHK
slot: features
order: 80
requires: [F-PLC-1, F-PLC-3]
source: [SRC-1]
hash: 631ea4fc2e32
---

G1: Freeze a folder as it is at one moment, to go back to later.
C1: A checkpoint is a complete picture of a folder at a date and time and never changes afterwards.
C2: Checkpoints are saved on demand, or by a repeating reminder such as once a month when the drive is connected.
C3: Files that have not changed since the previous checkpoint take no extra room when the drive allows it.
C4: Only the user deletes checkpoints.
AC1: Changing or deleting the original afterwards changes nothing in the checkpoint (UC-1).
AC2: Every checkpoint opens in File Explorer as an ordinary folder with all of its files (UC-1).
AC3: A second checkpoint with few changes takes little more room than the changed files, on a drive that supports it; otherwise the user is told beforehand how much room each one needs (UC-1).
AC4: A checkpoint that was interrupted is never shown as complete (UC-1).
AC5: When room runs out the user is told; no checkpoint is deleted to make room (UC-1).
