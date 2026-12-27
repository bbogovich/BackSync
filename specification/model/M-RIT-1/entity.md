---
id: M-RIT-1
title: File of an entry
status: active
version: 0.4.30
rev: 2
page: ARCH.2
slot: entities
order: 80
level: entity
realizes: [F-HLT-2]
hash: 9d83bd5d5510
refs: [M-HIS-1]
---

F1: path: string
F2: action: enum — copy, replace, remove, ask or skip
F3: reason: string · optional — why it was skipped, as a message key
F4: side: enum · optional — source or destination, the side that was written; empty when nothing was
R1: entry: → M-HIS-1 (1)
