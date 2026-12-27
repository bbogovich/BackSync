---
id: M-RUN-1
title: Run
status: active
version: 0.4.30
rev: 3
page: ARCH.2
slot: entities
order: 70
level: entity
realizes: [F-HLT-2]
hash: fa4e2c4cc3ca
refs: [M-HIS-1, M-LNK-1]
---

F1: runId: guid · key
F2: started: datetime
F3: ended: datetime · optional
F4: result: enum — complete, completeWithSkips, stopped, failed or held
F5: copied: integer
F6: replaced: integer
F7: removed: integer — kept in the entry of the history (M-HIS-1.F9) only
F8: skipped: integer · optional — files and folders left as they are; unknown for runs of layouts before 3
R1: link: → M-LNK-1 (1)
I1: A run without an end time MUST be read as stopped after a restart
