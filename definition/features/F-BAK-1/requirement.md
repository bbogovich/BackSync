---
id: F-BAK-1
title: Keep a backup up to date
status: active
version: 0.4.2
rev: 1
page: FEAT.BAK
slot: features
order: 60
requires: [F-PLC-1, F-PLC-3]
source: [SRC-1]
hash: c20128055de6
refs: [UC-1, UC-2]
---

G1: A second copy of a folder always shows the folder as it is now.
C1: Changes go one way only, from the original to the backup; the original is never changed.
C2: The original may be on the laptop or on the NAS; the backup may be on a USB drive, a NAS or another folder.
C3: Files changed or added inside the backup by hand are put back to match the original.
AC1: After an update, the backup holds exactly the files of the original, apart from those BackSync lists as skipped and the temporary and system files it always leaves out, such as Thumbs.db and the Mac's ._ files (UC-1).
AC2: No file of the original is changed, renamed or deleted by a backup (UC-1).
AC3: A NAS folder with no copy on the laptop is backed up to a USB drive connected to the laptop (UC-2).
AC4: The backup can be opened and copied in File Explorer on any Windows computer, without BackSync (UC-1).
AC5: The first run into a folder that already holds files which it would replace or remove says how many and changes nothing there until the user agrees (UC-1).
