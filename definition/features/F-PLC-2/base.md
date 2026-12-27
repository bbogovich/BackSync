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
<!-- file: prose.md -->
**Problem.** Windows gives drive letters in the order drives are connected. A backup task that says "E:" may one day write to, or erase from, the wrong drive.

**Change.** BackSync knows each drive the way a person knows a book: by what it is, not by the shelf it stands on. The partition name and the serial number asked for in the request are both kept; a marker on the drive is added because some USB cases report no serial number of their own.
<!-- file: usecases/UC-1.md -->
---
id: UC-1
title: Plug drives in, in any order
---

**Actor:** the user.

**Precondition:** two drives have been set up.

**Goal:** connect either or both without thinking about letters.

**Outcome:** each drive receives only its own files.
<!-- file: usecases/UC-2.md -->
---
id: UC-2
title: Answer a question about an unfamiliar drive
---

**Actor:** the user.

**Precondition:** a drive resembles a known one but does not match it fully.

**Goal:** say whether it is the known drive, a replacement or something else.

**Outcome:** the drive is known from now on, or left alone.
