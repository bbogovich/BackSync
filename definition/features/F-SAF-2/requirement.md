---
id: F-SAF-2
title: Stop before a suspiciously large change
status: active
version: 0.4.2
rev: 1
page: FEAT.SAF
slot: features
order: 140
requires: [F-MIR-1, F-BAK-1]
source: [SRC-1]
hash: d0a6223bded1
refs: [F-SAF-3, UC-1]
---

G1: A disaster on one side does not spread to the other before anyone notices.
C1: When a run would remove or replace an unusually large share of the files, it waits for the user.
C2: The question says what would happen in numbers and names examples.
AC1: Emptying the original folder of a 500-file backup removes nothing from the backup until the user agrees (UC-1).
AC2: The user can go ahead, undo by putting the files back, or leave it waiting (UC-1).
AC3: Ordinary work, up to 19 removed or replaced files in an hour, never triggers the question unless the folder is left empty (UC-1).
AC4: A run waits when it would remove or replace, on one side, at least 20 files that are at least a quarter of the files both sides last agreed on, counting each file once over the runs of the last hour (UC-1).
N1: Not in the request; added by the analysis. An exact copy repeats accidental deletions and the damage done by ransomware.
N2: Removals spread over many hours that stay below the numbers of AC4 in every hour are not asked about; the files are still set aside (F-SAF-3) unless that is switched off.
