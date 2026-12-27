---
id: F-MIR-1
title: Keep two folders the same
status: active
version: 0.4.2
rev: 1
page: FEAT.MIR
slot: features
order: 40
requires: [F-PLC-1, F-PLC-3]
source: [SRC-1]
hash: 838c40b9f2ad
refs: [F-SAF-3, UC-1]
---

G1: Work in either of two folders and find the same files in both.
C1: A new, changed, renamed or deleted file in either folder is repeated in the other.
C2: It works between any two kinds of place: laptop and laptop, laptop and NAS, laptop and USB drive, NAS and USB drive.
C3: What changed is judged against what both folders held after the last sync, never by which file looks newer.
C4: A file that a sync replaces or deletes is kept for a while in case it was a mistake (F-SAF-3).
AC1: For a task that runs by itself, a file saved in folder A appears in folder B, and a file saved in B appears in A, without the user doing anything (UC-1).
AC2: A file deleted in one folder is removed from the other (UC-1).
AC3: A change made straight on the NAS, by another computer, reaches the laptop within 20 minutes when comparing the two folders takes no more than 90 seconds (UC-1).
AC4: Changes made in both folders while they were apart are exchanged when they meet, file by file (UC-1).
AC5: A wrong clock on the NAS or another computer never makes an old version win (UC-1).
