---
id: F-RST-1
title: Get files back from a checkpoint
status: active
version: 0.2.0
rev: 0
page: FEAT.RST
slot: features
order: 90
requires: [F-CHK-1]
source: [SRC-1]
hash: 90ce8397427f
pins: [definition@0.4.2]
---

G1: Recover the right version of a file without knowing where backups are stored.
C1: For a chosen checkpoint, BackSync shows the files that have changed since and the files that have been deleted since.
C2: The user picks files or folders and puts them back where they were, or into another folder.
C3: Putting a file back never destroys the present version.
AC1: A file deleted after the checkpoint is listed as deleted and can be put back in its old place (UC-1).
AC2: A file changed after the checkpoint is listed as changed with both dates, and either version can be opened to look at before choosing (UC-1).
AC3: The version replaced by a restore can itself be brought back (UC-1).
AC4: Without the original folder, for example on a new computer, files can still be restored into any folder (UC-2).
