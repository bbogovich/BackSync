---
id: F-SAF-1
title: Ask when both versions changed
status: active
version: 0.4.2
rev: 1
page: FEAT.SAF
slot: features
order: 130
requires: [F-MIR-1, F-SAF-3]
source: [SRC-1]
hash: a33d486b3b7b
refs: [UC-1]
pins: [definition@0.4.3]
---

G1: BackSync never chooses between two edits of the same file.
C1: When a file changed on both sides since the last sync, that file waits; all others go on.
C2: A file changed on one side and deleted on the other is treated the same way.
C3: The user is notified and chooses one version, or keeps both.
AC1: While a file waits, neither version is changed or removed (UC-1).
AC2: The user sees both versions with place, date and size, and can open each before choosing (UC-1).
AC3: The version not chosen can be brought back for at least 30 days, also when setting aside is switched off (UC-1).
AC4: The question stays visible until it is answered, also after a restart (UC-1).
AC5: Two edits that produced the same contents raise no question (UC-1).
