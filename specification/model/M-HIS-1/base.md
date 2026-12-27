---
id: M-HIS-1
title: History entry
status: active
version: 0.4.30
rev: 0
page: ARCH.2
slot: entities
order: 75
level: entity
realizes: [F-HLT-2]
hash: fd2150775029
---

F1: entryId: integer · key — a later entry has a higher one
F2: kind: enum — run, putBack, restore, undo, fileAnswer, agreed, matchAnswer, driveAnswer, driveLeft, driveBack, placeLeft or placeBack
F3: started: datetime
F4: ended: datetime · optional — empty while it is going on
F5: names: string — of the task, and of the folders or drives, as they were then
F6: result: enum · optional — as M-RUN-1.F4
F7: copied: integer
F8: replaced: integer
F9: removed: integer
F10: skipped: integer
F11: asked: integer
F12: missing: integer — the bytes that were missing when there was no room
F13: answer: string · optional — with the file it was given for
F14: awaySince: datetime · optional — of a drive or computer that is back
R1: files: → M-RIT-1 (0..*)
R2: link: → M-LNK-1 (0..1) — the entry outlives it
I1: An entry without an end that is not going on MUST be read as stopped, with the numbers of the files noted for it
I2: An entry MUST be deleted with its files after 90 days
<!-- file: prose.md -->
Something that happened, for the history (R-HLT-002). It keeps the names of that day, because tasks and drives are changed and removed.

It is apart from the run (M-RUN-1), from which the status follows and which outlives it.
