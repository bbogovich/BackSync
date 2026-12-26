---
id: ADR-5
title: Checkpoints as complete ordinary folders
status: active
version: 0.3.0
rev: 1
page: ARCH.3
slot: decisions
order: 140
hash: 83487bd175df
---

D1: A checkpoint is a dated folder with a real copy of every file
O1: rejected: an archive or block store — smaller, but unreadable without BackSync
O2: rejected: only the changed files — no checkpoint would be complete by itself
O3: rejected: Windows shadow copies — tied to one disk and need administrator rights
O4: rejected: hard links to unchanged files, the method of `rsync --link-dest` — exFAT has none, and for a couple of GB they save nothing worth the risk of one damaged file in every checkpoint
C1: Each checkpoint needs the full space, which setup says
C2: Damage to one checkpoint cannot reach another; files are marked read-only against edits by accident
