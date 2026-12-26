---
id: M-LNK-1
title: Link
status: active
version: 0.4.18
rev: 2
page: ARCH.2
slot: entities
order: 40
level: entity
realizes: [F-BAK-2, F-HLT-1]
hash: 52e9ccb3890e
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
F8: recentChanges: list — path, side and time of each file that runs of the last hour have removed or replaced
F9: waitingFiles: list — path and side of each file that waits for the answer to a large change
I1: Each link MUST have its own baseline
