---
id: M-CHK-1
title: Checkpoint
status: active
version: 0.2.0
rev: 0
page: ARCH.2
slot: entities
order: 90
level: entity
realizes: [F-CHK-1]
hash: 6a0791ca2044
---

F1: checkpointId: guid · key
F2: taskName: string
F3: taken: datetime — start of the run
F4: finished: boolean — written last
F5: fileCount: integer
F6: totalSize: integer — bytes
F7: newSize: integer — bytes that were really written
F8: files: list — path, size, time and SHA-256 of each file
F9: skipped: list — path and reason of each file left out
I1: The list MUST be stored with the checkpoint on the drive, and MUST be sufficient to restore without the local store
<!-- file: prose.md -->
Stored as `checkpoint.json` beside the checkpoint's folder of files.
