---
id: F-MIR-2
title: Match two folders that have already drifted apart
status: active
version: 0.2.0
rev: 0
page: FEAT.MIR
slot: features
order: 50
requires: [F-MIR-1]
source: [SRC-1]
hash: ba94c535db02
---

G1: Folders that have been copied by hand for years can be brought together without losing a version.
C1: The first time, nothing is ever deleted: a file that exists on one side only is copied to the other.
C2: Files that differ are listed, with a choice for all of them or one by one.
C3: The user sees what will happen, in numbers, before anything is copied.
AC1: Identical files on both sides are recognised by their contents and not copied again, even when their dates differ (UC-1).
AC2: Before the first sync the user is shown how many files will be copied each way and how many differ (UC-1).
AC3: For files that differ the user can keep the newer one everywhere, keep one side everywhere, keep both, or decide one by one (UC-1).
AC4: Every version that is not kept can still be brought back afterwards (UC-1).
<!-- file: prose.md -->
**Problem.** The first sync is the dangerous one. There is no memory yet of what the folders used to agree on, so a file missing on one side may be new or may have been deleted, and nobody can tell.

**Change.** BackSync never guesses: it adds, it does not delete, and it asks about files that differ. A file deleted long ago on one side may come back; that is the price of not losing anything.
<!-- file: usecases/UC-1.md -->
---
id: UC-1
title: Bring two old copies together
---

**Actor:** the user.

**Precondition:** both folders contain files.

**Goal:** one agreed set of files on both sides.

**Outcome:** both folders match, and no version is lost.
