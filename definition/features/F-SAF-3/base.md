---
id: F-SAF-3
title: Bring back recently replaced or removed files
status: active
version: 0.2.0
rev: 0
page: FEAT.SAF
slot: features
order: 150
requires: [F-MIR-1, F-BAK-1]
source: [SRC-1]
hash: 7ff569cc8ada
---

G1: What a sync or a backup replaced or removed can be undone for a while.
C1: BackSync sets aside each file it replaces or removes, on the same drive, for 30 days by default.
C2: Set-aside files stay out of the way of the real folder.
AC1: A file removed from a backup yesterday can be put back today (UC-1).
AC2: Files set aside longer than the chosen time are deleted without questions (UC-1).
AC3: The time can be changed per task, or setting aside switched off, with a plain warning (UC-1).
N1: Not in the request; added by the analysis. The backup folder itself still equals the original exactly; set-aside files are kept apart from it.
<!-- file: prose.md -->
**Problem.** Live backup and mirroring repeat mistakes within a minute.

**Change.** A wastebasket for everything BackSync itself removes or replaces.
<!-- file: usecases/UC-1.md -->
---
id: UC-1
title: Undo a deletion that was copied
---

**Actor:** the user.

**Precondition:** the file was removed less than 30 days ago.

**Goal:** have it back.

**Outcome:** the file is back in its folder.
