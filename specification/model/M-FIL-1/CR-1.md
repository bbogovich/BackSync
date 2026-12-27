---
id: M-FIL-1.CR-1
target: M-FIL-1
kind: revision
version: 0.4.29
date: 2026-12-27
issue: "#26"
summary: "as built (#26): damaged files are put nowhere, live backups are checked against the drive, ticks, undo, another computer's drive, and marks for the tasks"
from: f5be2d9cb32b
to: 3fccd45f817e
---

## Clauses

@ F3 replace
- sizeA: integer — bytes on the source side
+ sizeA: integer — bytes on the source side; -1 after a file was put back there, so that it counts as changed
@ F5 edit
~ sizeB: integer — bytes on the destination [-side-]{+side; -1 as for F3+}
@ F8 insert after F7
+ broughtBack: A | B · optional — the side to which the user has put the path back since then; it is new for the other side, and not deleted

## Files

(none)
