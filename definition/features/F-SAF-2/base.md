---
id: F-SAF-2
title: Stop before a suspiciously large change
status: active
version: 0.2.0
rev: 0
page: FEAT.SAF
slot: features
order: 140
requires: [F-MIR-1, F-BAK-1]
source: [SRC-1]
hash: 943f8ab8b36e
---

G1: A disaster on one side does not spread to the other before anyone notices.
C1: When a run would remove or replace an unusually large share of the files, it waits for the user.
C2: The question says what would happen in numbers and names examples.
AC1: Emptying the original folder of a 500-file backup removes nothing from the backup until the user agrees (UC-1).
AC2: The user can go ahead, undo by putting the files back, or leave it waiting (UC-1).
AC3: Ordinary work, up to 19 removed or replaced files in an hour, never triggers the question unless the folder is left empty (UC-1).
N1: Not in the request; added by the analysis. An exact copy repeats accidental deletions and the damage done by ransomware.
<!-- file: prose.md -->
**Problem.** A perfect mirror copies perfect disasters: a folder dragged away by accident, a failing disk, ransomware.

**Change.** BackSync knows what a normal day looks like and asks when a day is not normal.
<!-- file: usecases/UC-1.md -->
---
id: UC-1
title: Be asked about a large change
---

**Actor:** the user.

**Precondition:** many files disappeared or changed at once.

**Goal:** find out whether it was intended.

**Outcome:** the change goes ahead, or the files are put back.
