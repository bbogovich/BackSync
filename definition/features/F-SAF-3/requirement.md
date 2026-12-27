---
id: F-SAF-3
title: Bring back recently replaced or removed files
status: active
version: 0.4.3
rev: 2
page: FEAT.SAF
slot: features
order: 150
requires: [F-MIR-1, F-BAK-1]
source: [SRC-1]
hash: 9cb675dade15
refs: [UC-1]
---

G1: What a sync or a backup replaced or removed can be undone for a while.
C1: BackSync sets aside each file it replaces or removes, on the same drive, for 30 days by default.
C2: Set-aside files stay out of the way of the real folder.
AC1: A file removed from a backup yesterday can be put back today (UC-1).
AC2: Files set aside longer than the chosen time are deleted without questions, within a day while their place is connected (UC-1).
AC3: The time can be 7, 30 or 90 days per task, or setting aside switched off, with a plain warning (UC-1).
AC4: What is replaced or removed by the first match of two folders kept the same, by an answer about a file, by putting files back or by bringing a file back is kept for at least 30 days, whatever the task's setting; the first run of a backup and a large change you go ahead with follow the task's setting (UC-1).
N1: Not in the request; added by the analysis. The backup folder itself still equals the original exactly; set-aside files are kept apart from it.
