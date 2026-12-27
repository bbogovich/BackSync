---
id: F-MIR-2
title: Match two folders that have already drifted apart
status: active
version: 0.4.2
rev: 1
page: FEAT.MIR
slot: features
order: 50
requires: [F-MIR-1, F-SAF-3]
source: [SRC-1]
hash: 7fc48be95f63
refs: [UC-1]
pins: [definition@0.4.3]
---

G1: Folders that have been copied by hand for years can be brought together without losing a version.
C1: The first time, nothing is ever deleted: a file that exists on one side only is copied to the other.
C2: Files that differ are listed, with a choice for all of them or one by one.
C3: The user sees what will happen, in numbers, before anything is copied.
AC1: Identical files on both sides are recognised by their contents and not copied again, even when their dates differ (UC-1).
AC2: Before the first sync the user is shown how many files will be copied each way and how many differ (UC-1).
AC3: For files that differ the user can keep the newer one everywhere, keep one side everywhere, keep both, or decide one by one (UC-1).
AC4: Every version that is not kept can still be brought back for at least 30 days, also when setting aside is switched off (UC-1).
