---
id: F-PLC-1
title: Choose any folder as a place
status: active
version: 0.3.0
rev: 1
page: FEAT.PLC
slot: features
order: 10
source: [SRC-1, SRC-2]
hash: 8e8d39bf66a9
refs: [UC-1]
---

G1: The user can pick any two folders to work with, wherever they are, without knowing about paths or drive letters.
C1: A place is a folder on the computer, on the network drive (NAS), or on an external USB drive.
C2: Any kind of place can be a source or a destination, so a NAS folder can be backed up to a USB drive without a copy on the laptop.
C3: Every place has a friendly name that is used everywhere instead of its path.
AC1: A folder on an internal drive, a folder on a network share and a folder on a USB drive can each be chosen on either side of a task (UC-1).
AC2: A NAS folder chosen through a mapped drive letter keeps working when that letter changes (UC-1).
AC3: A folder that cannot be written to, or that BackSync cannot use, is refused at once with the reason and what to do (UC-1).
AC4: A place on a NAS works whether it is reached as a normal network share or through the NAS maker's own drive-mapping software (UC-1).
N1: On this user's My Cloud Home, private shares are mapped as network drives with a letter (SRC-2). WD's own article describes this differently; what the user sees counts.
