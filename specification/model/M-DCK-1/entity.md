---
id: M-DCK-1
title: Drive check
status: active
version: 0.4.31
rev: 0
page: ARCH.2
slot: entities
order: 91
level: entity
realizes: [F-HLT-2]
hash: 6b166fbdc936
refs: [M-DMG-1]
---

F1: targetId: guid · key — of the drive or the network place
F2: started: datetime · optional — of a check that is not complete; empty when there is none
F3: part: string — the backup or checkpoint that it is at; empty at the start
F4: path: string — the last file that was read
F5: files: integer — that were compared so far
F6: bytes: integer — that were read so far
F7: unjudged: integer — the files that could not be compared
F8: totalFiles: integer
F9: totalBytes: integer
F10: last: optional — start, end, files, bytes, damaged and unjudged of the last complete check
F11: reminded: datetime · optional — when the user was reminded
R1: damaged: → M-DMG-1 (0..*)
I1: What was found MUST be written together with the position after it
I2: A check that is complete MUST replace F10 and empty F2, F3 and F4
I3: A new check MUST delete what the one before had found, and MUST keep F10 until it is complete
