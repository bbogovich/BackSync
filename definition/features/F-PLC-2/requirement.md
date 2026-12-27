---
id: F-PLC-2
title: Recognise external drives whatever their letter
status: active
version: 0.4.2
rev: 1
page: FEAT.PLC
slot: features
order: 20
requires: [F-PLC-1]
source: [SRC-1]
hash: 4e7c1df47c17
refs: [UC-1, UC-2]
---

G1: The right drive is always used, regardless of the port, the order of connection or the drive letter.
C1: A drive is recognised by an identity made of a hidden marker BackSync writes on it, the partition's serial number and the drive's hardware serial number.
C2: The partition name is recorded and shown so that a person can tell drives apart, but a name alone never identifies a drive.
C3: When the identity is doubtful, BackSync asks and copies nothing until it is answered.
AC1: Two known drives connected in either order, with swapped letters, are each matched to their own tasks (UC-1).
AC2: A different drive that has the same partition name and the same letter as a known drive is never written to (UC-1).
AC3: Renaming the partition of a known drive does not stop it being recognised (UC-1).
AC4: A drive that was erased by formatting, or replaced, is not used silently: the user is asked what it is when it still resembles a known drive, and it is otherwise left unused (UC-2).
AC5: A sector-by-sector copy connected together with its original is not used until the user has answered (UC-2).
N1: A sector-by-sector copy of a known drive, connected without the original, carries its marker and partition serial number and is taken for it.
