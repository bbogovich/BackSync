---
id: M-DMG-1
title: Damaged copy
status: active
version: 0.4.31
rev: 0
page: ARCH.2
slot: entities
order: 92
level: entity
realizes: [F-HLT-2]
hash: edabb9993124
refs: [M-CHK-1, M-LNK-1]
---

F1: part: string · key — the backup (M-LNK-1) or the checkpoint (M-CHK-1)
F2: path: string · key — empty when the whole folder is concerned
F3: taskName: string — as it was then
F4: taken: datetime · optional — of the checkpoint; empty for a backup
F5: folder: string — of the checkpoint, below the place on the drive
F6: reason: enum — missing, unreadable, different, differsFromOriginal, folderMissing or listUnreadable
I1: It MUST be deleted when the file was copied again or is found to be right, and MUST NOT be shown when its backup or checkpoint is gone
