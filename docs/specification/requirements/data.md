---
title: "Requirements: Stored data"
spec_version: 0.2.0
status: draft
updated: 2026-12-25
page_id: REQ.DAT
---

# Requirements: Stored data

### R-DAT-001 — What is stored, and where

**Requires:** R-PLC-001

**Requirement.** The memory stays on the laptop; a small copy of the settings travels with each drive.

**Rationale.** When the laptop is lost, the drive alone must be enough to go on. A new, empty laptop must not be mistaken for a folder whose files were deleted, so tasks arrive paused.

**Verification.** Core tests that end the process at random moments.

| | Statement |
|---|---|
| C1 | A-STORE-1 MUST keep its database and logs in the user's local application data folder under `BackSync`. |
| C2 | A-STORE-1 MUST survive a power cut at any moment without losing a completed baseline entry. |
| C3 | A-STORE-1 MUST make a copy of a damaged database, start with an empty one, and tell the user that a first match is needed. |
| C4 | A-STORE-1 MUST write a copy of tasks and places, without file lists or history, to `.backsync-drive` of each backup drive after each change to them. |
| C5 | "Load from a drive" MUST bring in those tasks paused, and ask for each folder that is not found. |
| C6 | Tasks brought in from a drive MUST begin with a first match, and a backup among them MUST NOT remove files before the user has continued it. |
| C7 | BackSync MUST NOT send any data over the internet. |
| C8 | A-STORE-1 MUST carry data over from older versions of its database, and MUST refuse a newer one with a message. |
| V1 | Watching the network during a day of use shows connections to the NAS only. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.2.0 | 2026-12-25 | Page created |
