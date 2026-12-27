---
id: M-RIT-1
title: Run item
status: active
version: 0.2.0
rev: 0
page: ARCH.2
slot: entities
order: 80
level: entity
realizes: [F-HLT-2]
hash: 926b1b427980
---

F1: path: string
F2: action: enum — copy, replace, remove, ask or skip
F3: reason: string · optional — why it was skipped, as a message key
F4: side: enum — source or destination, the side that was written
<!-- file: prose.md -->
What happened to one file; the source for searching the history.
