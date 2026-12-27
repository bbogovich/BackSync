---
id: R-RST-002
title: Putting files back
status: active
version: 0.4.29
rev: 1
page: REQ.RST
slot: reqs
order: 40
source: [F-RST-1.C2, F-RST-1.C3, F-RST-1.AC3, F-RST-1.AC4, F-SAF-3.AC1]
constrained_by: [A-CHK-1, A-COPY-1]
design: [SCR-REST-01.E5, SCR-REST-01.E6, SCR-REST-01.S4, SCR-REST-01.S5, SCR-REST-01.S6]
requires: [R-RST-001, R-CPY-002]
hash: acb69ec9ac29
pins: [specification@0.4.24]
refs: [A-CHK-1]
---

C1: A-CHK-1 MUST copy chosen files to their old paths, make missing folders, and clear the read-only mark.
C2: A-CHK-1 MUST set aside a present file before it is replaced, for at least 30 days, even when the task keeps nothing.
C3: A-CHK-1 MUST compare the fingerprint of each restored file with the checkpoint's list, and name each file that differs.
C4: A-CHK-1 MUST restore into any folder the user picks, without replacing files there, by adding a number to a name that is taken.
C5: A-CHK-1 MUST list and restore checkpoints and live backups found on a drive that this computer does not know.
C6: A-CHK-1 MUST list set-aside files of all present places, newest first, with the days left, and bring them back.
C7: A restored file MUST count as a new change for every task that involves its folder.
C8: A-CHK-1 MUST NOT put a file in place when it differs from the checkpoint's list; the present file stays.
C9: A-CHK-1 MUST check each file restored from a live backup, which has no list, against the file on the drive.
C10: A-CHK-1 MUST only read a drive that this computer does not know.
C11: A-CHK-1 MUST leave a present file that is in use or cannot be set aside, and name it.
V1: Restoring and then undoing the restore leaves the folder as it was.
