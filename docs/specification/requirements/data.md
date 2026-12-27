---
title: "Requirements: Stored data"
spec_version: 0.4.33
status: draft
updated: 2026-12-27
page_id: REQ.DAT
---

# Requirements: Stored data

### R-DAT-001 — What is stored, and where

**Requires:** R-PLC-001

**Requirement.** The memory stays on the laptop; a small copy of the settings travels with each drive.

**Rationale.** When the laptop is lost, the drive alone must be enough to go on. A new, empty laptop must not be mistaken for a folder whose files were deleted, so tasks arrive paused and know nothing of what their folders held.

The names of tasks, folders, drives and the computer can be read by whoever has the drive, as the files of the backup can; the settings say so. When the other computer stays in use, both write to the same folder on the drive. BackSync cannot see that from here, so the user is told to stop its tasks first. The checkpoints of the other computer can be brought back as before, but no task here counts or deletes them.

**Verification.** Core tests that end the process at random moments. Store tests that load the copy of one computer on another, with real folders.

| | Statement |
|---|---|
| C1 | A-STORE-1 MUST keep its database and logs in the user's local application data folder under `BackSync`. |
| C2 | A-STORE-1 MUST survive a power cut at any moment without losing a completed baseline entry. |
| C3 | A-STORE-1 MUST make a copy of a damaged database, start with an empty one, and tell the user that a first match is needed. |
| C4 | A-STORE-1 MUST write a copy of tasks, places and the settings for new tasks and names to leave out, without file lists, history or sign-ins, to `.backsync-drive` of each drive that holds a backup, within a minute after each change to them or after the drive comes back; as a whole or not at all, never to a drive that is not recognised or is being let go, and a copy that fails MUST NOT end a run. |
| C5 | "Load from a drive" MUST bring in those tasks paused, and ask for each folder that is not found by its own marker; it MUST NOT open an address on the network before the user has chosen "Load". |
| C6 | Tasks brought in from a drive MUST NOT take over any baseline: they begin with a first match, and a backup among them MUST NOT replace or remove files before the user has continued it and answered what its first run asks. Files that were set aside there MUST NOT be deleted before the task has run here. |
| C7 | BackSync MUST NOT send any data over the internet. |
| C8 | A-STORE-1 MUST carry data over from older versions of its database, and MUST refuse a newer one with a message. |
| C9 | Each computer MUST have its own file `settings-<computer id>.json` on the drive, and MUST NOT write over that of another computer or of a newer version. |
| C10 | A copy that is read MUST be checked as a whole before anything is stored; one that is damaged, too large, of a newer version, or whose paths lead elsewhere MUST NOT be loaded, and the user MUST be told which drive it is on. |
| C11 | Loading MUST NOT change a task that has run on this computer. A task from another computer MUST get an identity of its own, the same each time, so that neither computer takes the unfinished checkpoints and set-aside files of the other for its own. |
| C12 | The settings for new tasks and the names to leave out MUST be taken over only when this computer has no tasks; otherwise the user is told which names differ. |
| C13 | The report for someone who helps MUST NOT contain names of files, folders, tasks, computers or drives; the user MUST see it before it is saved, and A-UI-1 MUST NOT send it. |
| V1 | Watching the network during a day of use shows connections to the NAS only. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.33 | 2026-12-27 | as built (#30): files to leave out and what happens when the list changes, the copy of the settings on each backup drive, loading it on a new computer, about and report |
| 0.2.0 | 2026-12-25 | Page created |
| 0.2.0 | 2026-12-25 | Page created |
