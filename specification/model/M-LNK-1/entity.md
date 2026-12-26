---
id: M-LNK-1
title: Link
status: active
version: 0.4.9
rev: 1
page: ARCH.2
slot: entities
order: 40
level: entity
realizes: [F-BAK-2, F-HLT-1]
hash: e8b54385ab70
refs: [M-FIL-1, M-PLC-1, M-RUN-1]
---

F1: linkId: guid · key
F2: remindDays: integer — 7, 14, 30, 45 or 90
F3: lastSuccess: datetime · optional — end of the last complete run without skipped files
F4: lastRun: datetime · optional
F5: matched: boolean — whether the first match has been done
F6: created: datetime — counts for the lateness while there is no last success
F7: lastReminded: datetime · optional — when the user was last told that the link is late
R1: destination: → M-PLC-1 (1)
R2: baseline: → M-FIL-1 (0..*)
R3: runs: → M-RUN-1 (0..*)
I1: Each link MUST have its own baseline
