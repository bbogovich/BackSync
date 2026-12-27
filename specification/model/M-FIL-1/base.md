---
id: M-FIL-1
title: Baseline entry
status: active
version: 0.2.0
rev: 0
page: ARCH.2
slot: entities
order: 50
level: entity
realizes: [F-MIR-1]
hash: f5be2d9cb32b
---

F1: path: string · key — relative, with "/" between folders
F2: isFolder: boolean
F3: sizeA: integer — bytes on the source side
F4: timeA: datetime — modified time on the source side, UTC
F5: sizeB: integer — bytes on the destination side
F6: timeB: datetime — modified time on the destination side, UTC
F7: hash: string · optional — SHA-256 of the contents
I1: An entry MUST describe a state in which both sides had the same contents
I2: Paths that differ only in upper and lower case MUST be the same entry
<!-- file: prose.md -->
Sizes and times are kept for each side separately, so that times are only ever compared with an earlier time from the same side.
