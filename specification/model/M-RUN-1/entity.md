---
id: M-RUN-1
title: Run
status: active
version: 0.4.9
rev: 1
page: ARCH.2
slot: entities
order: 70
level: entity
realizes: [F-HLT-2]
hash: 6aa9cd793336
refs: [M-LNK-1, M-RIT-1]
---

F1: runId: guid · key
F2: started: datetime
F3: ended: datetime · optional
F4: result: enum — complete, completeWithSkips, stopped, failed or held
F5: copied: integer
F6: replaced: integer
F7: removed: integer
F8: skipped: integer · optional — files and folders left as they are; unknown for runs of layouts before 3
R1: link: → M-LNK-1 (1)
R2: items: → M-RIT-1 (0..*)
I1: A run without an end time MUST be read as stopped after a restart
