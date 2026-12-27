---
id: F-SAF-1
title: Ask when both versions changed
status: active
version: 0.2.0
rev: 0
page: FEAT.SAF
slot: features
order: 130
requires: [F-MIR-1]
source: [SRC-1]
hash: ec9dc47b568d
---

G1: BackSync never chooses between two edits of the same file.
C1: When a file changed on both sides since the last sync, that file waits; all others go on.
C2: A file changed on one side and deleted on the other is treated the same way.
C3: The user is notified and chooses one version, or keeps both.
AC1: While a file waits, neither version is changed or removed (UC-1).
AC2: The user sees both versions with place, date and size, and can open each before choosing (UC-1).
AC3: The version not chosen can be brought back later (UC-1).
AC4: The question stays visible until it is answered, also after a restart (UC-1).
AC5: Two edits that produced the same contents raise no question (UC-1).
<!-- file: prose.md -->
**Problem.** It will be rare, because one person edits in one place at a time, but guessing wrong would destroy work.

**Change.** That one file waits for an answer; nothing else does.
<!-- file: usecases/UC-1.md -->
---
id: UC-1
title: Decide which version is right
---

**Actor:** the user.

**Precondition:** a file was changed on both sides.

**Goal:** keep the right one, or both.

**Outcome:** both sides hold the chosen version.
