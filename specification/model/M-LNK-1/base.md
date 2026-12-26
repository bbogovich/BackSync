---
id: M-LNK-1
title: Link
status: active
version: 0.2.0
rev: 0
page: ARCH.2
slot: entities
order: 40
level: entity
realizes: [F-BAK-2, F-HLT-1]
hash: cb2e4e7e4b23
---

F1: linkId: guid · key
F2: remindDays: integer — 7, 14, 30, 45 or 90
F3: lastSuccess: datetime · optional — end of the last complete run without skipped files
F4: lastRun: datetime · optional
F5: matched: boolean — whether the first match has been done
R1: destination: → M-PLC-1 (1)
R2: baseline: → M-FIL-1 (0..*)
R3: runs: → M-RUN-1 (0..*)
I1: Each link MUST have its own baseline
<!-- file: prose.md -->
A source and one destination. Two backup drives are two links with separate memories.
