---
title: "Features: Getting files back"
def_version: 0.2.0
status: draft
updated: 2026-12-25
page_id: FEAT.RST
---

# Features: Getting files back

### F-RST-1 — Get files back from a checkpoint

**Requires:** F-CHK-1

**Problem.** Backups are only as good as the day they are needed, and that day is stressful.

**Change.** Start from what is missing or different, not from a folder tree of old copies.

**F-RST-1.UC-1 — Recover a deleted or spoiled file**

**Actor:** the user.

**Precondition:** a checkpoint from before the mistake; its drive is connected.

**Goal:** have the old version again.

**Outcome:** the file is back, and the present version is kept aside.

**F-RST-1.UC-2 — Recover on a new computer**

**Actor:** the user.

**Precondition:** a backup drive and a new laptop with BackSync.

**Goal:** get the files back.

**Outcome:** the chosen files are on the new laptop.

| | Statement |
|---|---|
| G1 | Recover the right version of a file without knowing where backups are stored. |
| C1 | For a chosen checkpoint, BackSync shows the files that have changed since and the files that have been deleted since. |
| C2 | The user picks files or folders and puts them back where they were, or into another folder. |
| C3 | Putting a file back never destroys the present version. |
| AC1 | A file deleted after the checkpoint is listed as deleted and can be put back in its old place (UC-1). |
| AC2 | A file changed after the checkpoint is listed as changed with both dates, and either version can be opened to look at before choosing (UC-1). |
| AC3 | The version replaced by a restore can itself be brought back (UC-1). |
| AC4 | Without the original folder, for example on a new computer, files can still be restored into any folder (UC-2). |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.2.0 | 2026-12-25 | Page created |
