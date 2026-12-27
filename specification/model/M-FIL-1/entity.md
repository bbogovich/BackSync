---
id: M-FIL-1
title: Baseline entry
status: active
version: 0.4.29
rev: 1
page: ARCH.2
slot: entities
order: 50
level: entity
realizes: [F-MIR-1]
hash: 3fccd45f817e
---

F1: path: string · key — relative, with "/" between folders
F2: isFolder: boolean
F3: sizeA: integer — bytes on the source side; -1 after a file was put back there, so that it counts as changed
F4: timeA: datetime — modified time on the source side, UTC
F5: sizeB: integer — bytes on the destination side; -1 as for F3
F6: timeB: datetime — modified time on the destination side, UTC
F7: hash: string · optional — SHA-256 of the contents
F8: broughtBack: A | B · optional — the side to which the user has put the path back since then; it is new for the other side, and not deleted
I1: An entry MUST describe a state in which both sides had the same contents
I2: Paths that differ only in upper and lower case MUST be the same entry
