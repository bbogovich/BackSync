---
id: R-CPY-002
title: Setting files aside
status: active
version: 0.4.33
rev: 5
page: REQ.CPY
slot: reqs
order: 110
source: [F-SAF-3.C1, F-SAF-3.C2, F-SAF-3.AC1, F-SAF-3.AC2, F-SAF-3.AC3, F-MIR-1.C4, F-SAF-1.AC3]
constrained_by: [A-COPY-1]
design: [DLG-SETUP-03.E4, SCR-SET-01.E2]
requires: [R-CPY-001]
hash: 6d798bd817c8
refs: [A-COPY-1, A-UI-1, R-DAT-001, R-SAF-001, R-SAF-002, R-SYN-002]
---

C1: A-COPY-1 MUST move each file it is about to replace or remove to `.backsync/removed/<date and time of the run>/<path>` of the same place, before it does so; the date and time are in UTC, written `yyyy-MM-dd HH-mm-ssZ`, with `-2`, `-3` and so on after them when the path is taken there.
C2: A-COPY-1 MUST store with each set-aside file the time, the task, the reason, the keepDays that applied and whether they stay as they are (C3), as one line of JSON in `<date and time of the run>.jsonl` beside the folder, before it moves the file.
C3: A-COPY-1 MUST delete set-aside files older than the task's keepDays once a day while the place is present, but not for a task that has not run on this computer yet (R-DAT-001.C6); for a file that an answer to a file question (R-SAF-001.C4), "Put them back" (R-SAF-002.C7), a first match (C10) or bringing a file back (C6) set aside, the keepDays stored with it, at least 30, count instead.
C4: With keepDays 0, A-COPY-1 MUST remove and replace directly, except where C6, C10, R-SAF-001.C4 or "Put them back" (R-SAF-002.C7) keeps the file for 30 days, and A-UI-1 MUST warn when this is chosen.
C5: When a drive lacks room, A-COPY-1 MUST NOT delete set-aside files before their time, and MUST offer this to the user when the oldest of them would make up for the missing room.
C6: Bringing a file back MUST put it at its old path and set aside a present file of that name for at least 30 days, also with keepDays 0.
C7: When a new version does not get the real name, A-COPY-1 MUST put the earlier one back.
C8: A-COPY-1 MUST ignore a record whose path leads out of its folder, through a link, or to BackSync's own files.
C9: When the task is gone, or its keepDays is 0 now, the keepDays stored with a set-aside file MUST count for C3.
C10: A-COPY-1 MUST set aside what a first match (R-SYN-002) replaces and keep it for at least 30 days, also when keepDays is less.
V1: No code path removes a user's file without passing through this requirement or keepDays 0.
