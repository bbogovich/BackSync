---
id: F-MIR-1
title: Keep two folders the same
status: active
version: 0.2.0
rev: 0
page: FEAT.MIR
slot: features
order: 40
requires: [F-PLC-1, F-PLC-3]
source: [SRC-1]
hash: 22522a0d3b8a
---

G1: Work in either of two folders and find the same files in both.
C1: A new, changed, renamed or deleted file in either folder is repeated in the other.
C2: It works between any two kinds of place: laptop and laptop, laptop and NAS, laptop and USB drive, NAS and USB drive.
C3: What changed is judged against what both folders held after the last sync, never by which file looks newer.
C4: A file that a sync replaces or deletes is kept for a while in case it was a mistake (F-SAF-3).
AC1: A file saved in folder A appears in folder B, and a file saved in B appears in A, without the user doing anything (UC-1).
AC2: A file deleted in one folder is removed from the other (UC-1).
AC3: A change made straight on the NAS, by another computer, reaches the laptop within 20 minutes on a NAS of normal size (UC-1).
AC4: Changes made in both folders while they were apart are exchanged when they meet, file by file (UC-1).
AC5: A wrong clock on the NAS or another computer never makes an old version win (UC-1).
<!-- file: prose.md -->
**Problem.** The same files are kept on the laptop and the NAS, edited in one or the other, and the copies drift apart.

**Change.** Two folders become one set of files kept in two places. BackSync remembers what both held when they last agreed. That memory is what lets it tell "new here" from "deleted there", which a plain comparison of two folders cannot do.
<!-- file: usecases/UC-1.md -->
---
id: UC-1
title: Work in either folder
---

**Actor:** the user.

**Precondition:** the two folders have been matched once.

**Goal:** always find the current files, on whichever side.

**Outcome:** both folders hold the same files.
