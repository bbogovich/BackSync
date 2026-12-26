---
id: F-CHK-1.CR-1
target: F-CHK-1
kind: revision
version: 0.3.0
date: 2026-12-25
issue: "#32"
summary: "SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32)"
from: 631ea4fc2e32
to: 95f683c21af1
---

## Clauses

@ meta.source
- [SRC-1]
+ [SRC-1, SRC-2]
@ C3 replace
- Files that have not changed since the previous checkpoint take no extra room when the drive allows it.
+ Each checkpoint has its own copy of every file, so damage to one checkpoint cannot reach another.
@ AC3 replace
- A second checkpoint with few changes takes little more room than the changed files, on a drive that supports it; otherwise the user is told beforehand how much room each one needs (UC-1).
+ The user is told beforehand how much room each checkpoint needs (UC-1).

## Files

(none)
