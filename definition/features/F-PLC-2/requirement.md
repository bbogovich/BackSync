---
id: F-PLC-2
title: Recognise external drives whatever their letter
status: active
version: 0.2.0
rev: 0
page: FEAT.PLC
slot: features
order: 20
requires: [F-PLC-1]
source: [SRC-1]
hash: 74773d959e2c
---

G1: The right drive is always used, regardless of the port, the order of connection or the drive letter.
C1: A drive is recognised by an identity made of a hidden marker BackSync writes on it, the partition's serial number and the drive's hardware serial number.
C2: The partition name is recorded and shown so that a person can tell drives apart, but a name alone never identifies a drive.
C3: When the identity is doubtful, BackSync asks and copies nothing until it is answered.
AC1: Two known drives connected in either order, with swapped letters, are each matched to their own tasks (UC-1).
AC2: A different drive that has the same partition name and the same letter as a known drive is never written to (UC-1).
AC3: Renaming the partition of a known drive does not stop it being recognised (UC-1).
AC4: A drive that was copied sector by sector, erased or replaced is not used silently; the user is asked what it is (UC-2).
