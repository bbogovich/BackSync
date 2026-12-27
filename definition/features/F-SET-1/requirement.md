---
id: F-SET-1
title: Set up in plain language
status: active
version: 0.4.2
rev: 1
page: FEAT.SET
slot: features
order: 180
requires: [F-PLC-1]
source: [SRC-1]
hash: fa9905201889
refs: [UC-1]
---

G1: A person without technical knowledge sets up the right kind of task the first time.
C1: The user chooses by purpose, not by technique: keep two folders the same, keep a backup up to date, or save a checkpoint.
C2: Each choice says what happens to deleted files, which is the difference that matters most.
C3: Before a task is created, a summary says in full sentences what BackSync will do and what it will never do.
AC1: Setting up any of the scenarios in SRC-1 needs no word from this list: sync direction, mirror, incremental, snapshot, UNC, volume, GUID, hash (UC-1).
AC2: Folders that cannot work together are refused with the reason: one folder twice, a folder inside the other, a whole drive as destination, a folder that a backup and another task would both write to, or tasks that would pass changes on in a circle (UC-1).
AC3: The summary names both folders, the direction, what happens to deleted files and when it runs (UC-1).
AC4: Before the first run BackSync checks that there is enough room and that the drive can hold the largest files (UC-1).
