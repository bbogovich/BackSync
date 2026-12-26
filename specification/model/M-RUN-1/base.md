---
id: M-RUN-1
title: Run
status: active
version: 0.2.0
rev: 0
page: ARCH.2
slot: entities
order: 70
level: entity
realizes: [F-HLT-2]
hash: d70f631882a0
---

F1: runId: guid · key
F2: started: datetime
F3: ended: datetime · optional
F4: result: enum — complete, completeWithSkips, stopped, failed or held
F5: copied: integer
F6: replaced: integer
F7: removed: integer
R1: link: → M-LNK-1 (1)
R2: items: → M-RIT-1 (0..*)
I1: A run without an end time MUST be read as stopped after a restart
<!-- file: prose.md -->
One pass over one link.
