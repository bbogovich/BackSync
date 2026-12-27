---
title: "Requirements: Getting files back"
spec_version: 0.4.29
status: draft
updated: 2026-12-27
page_id: REQ.RST
---

# Requirements: Getting files back

### R-RST-001 — Showing what changed since a checkpoint

**Requires:** R-CHK-001, R-SCN-001

**Requirement.** The question "what is missing or different?" is answered first; the full list is there too.

A renamed file appears as deleted under its old name.

**Rationale.** People look for something they miss; they do not browse backups.

**Verification.** Core tests with small trees, and one timing test.

| | Statement |
|---|---|
| C1 | A-CHK-1 MUST list as deleted each file of the checkpoint that is not in the folder now. |
| C2 | A-CHK-1 MUST list as changed each file whose size differs, or whose time differs by more than 2 seconds and whose contents differ. |
| C3 | A-CHK-1 MUST NOT list as deleted or changed a file that it could not look at, because the folder is away, cannot be read, is a link or is only online; it MUST give it as not known, with the reason. |
| C4 | A-UI-1 MUST show for each file the date and size then and now, and filter by name. |
| C5 | A-UI-1 MUST open an old version from a temporary read-only copy. |
| C6 | A-UI-1 MUST show the first results within 5 seconds for a checkpoint of 50,000 files on an internal disk. |
| V1 | A file that was only copied anew, with the same contents, is not listed as changed. |

---

### R-RST-002 — Putting files back

**Requires:** R-RST-001, R-CPY-002

**Requirement.** Restoring is itself harmless: what it replaces is set aside, and the checkpoint is only read.

**Rationale.** People restore under stress and sometimes choose the wrong date.

**A damaged file is not put back**, not even under another name: C3 asks that it is named, and only leaving the present file
loses nothing. Another checkpoint may have it undamaged. The user can still copy the damaged one in File Explorer.

**Verification.** Core tests, and a manual test on a second computer.

| | Statement |
|---|---|
| C1 | A-CHK-1 MUST copy chosen files to their old paths, make missing folders, and clear the read-only mark. |
| C2 | A-CHK-1 MUST set aside a present file before it is replaced, for at least 30 days, even when the task keeps nothing. |
| C3 | A-CHK-1 MUST compare the fingerprint of each restored file with the checkpoint's list, and name each file that differs. |
| C4 | A-CHK-1 MUST restore into any folder the user picks, without replacing files there, by adding a number to a name that is taken. |
| C5 | A-CHK-1 MUST list and restore checkpoints and live backups found on a drive that this computer does not know. |
| C6 | A-CHK-1 MUST list set-aside files of all present places, newest first, with the days left, and bring them back. |
| C7 | A restored file MUST count as a new change for every task that involves its folder. |
| C8 | A-CHK-1 MUST NOT put a file in place when it differs from the checkpoint's list; the present file stays. |
| C9 | A-CHK-1 MUST check each file restored from a live backup, which has no list, against the file on the drive. |
| C10 | A-CHK-1 MUST only read a drive that this computer does not know. |
| C11 | A-CHK-1 MUST leave a present file that is in use or cannot be set aside, and name it. |
| V1 | Restoring and then undoing the restore leaves the folder as it was. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.29 | 2026-12-27 | as built (#26): damaged files are put nowhere, live backups are checked against the drive, ticks, undo, another computer's drive, and marks for the tasks |
| 0.4.28 | 2026-12-27 | as built (#25): C3 covers every file that could not be looked at and gives it as not known; the test cases name their tests |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.28 | 2026-12-27 | as built (#25): C3 covers every file that could not be looked at and gives it as not known; the test cases name their tests |
| 0.2.0 | 2026-12-25 | Page created |
