---
id: M-TSK-1
title: Task
status: active
version: 0.4.24
rev: 1
page: ARCH.2
slot: entities
order: 30
level: entity
realizes: [F-MIR-1, F-BAK-1, F-CHK-1]
hash: ab14153277eb
refs: [M-LNK-1, M-PLC-1]
---

F1: taskId: guid · key
F2: name: string — shown to the user
F3: purpose: enum — same, backup or checkpoint
F4: mode: enum — automatic or onRequest
F5: repeat: enum · optional — week, month or quarter, for a checkpoint
F6: keepDays: integer — 0, 7, 30 or 90; how long files are set aside
F7: exclude: string[] — name patterns in addition to the common ones; stored, but nothing sets or applies it yet
F8: paused: boolean
R1: source: → M-PLC-1 (1) — the original, or the first folder
R2: links: → M-LNK-1 (1..*) — the other sides
I1: A task with purpose same or checkpoint MUST have exactly one link
