---
title: "Requirements: Checkpoints"
spec_version: 0.3.0
status: draft
updated: 2026-12-25
page_id: REQ.CHK
---

# Requirements: Checkpoints

### R-CHK-001 — Saving a checkpoint

**Requires:** R-CPY-001, R-CPY-003

**Requirement.** A checkpoint is a dated folder with everything in it. Every checkpoint is a full copy.

**Rationale.** The user can open any checkpoint in File Explorer, even years later on another computer. Marking files read-only protects them from being edited by accident.

The drives are exFAT, which has no hard links, and the folders hold a couple of GB (SRC-2). Twelve monthly checkpoints of 2 GB are 24 GB.

**Verification.** Core tests on real temporary folders, because read-only marks need a real file system.

| | Statement |
|---|---|
| C1 | A-CHK-1 MUST write a checkpoint to `BackSync Checkpoints/<task name>/<yyyy-MM-dd HHmm>/` in the destination, with all files under their own names and paths. |
| C2 | A-CHK-1 MUST copy every file into each checkpoint, and MUST NOT share stored files between checkpoints. |
| C3 | A-UI-1 MUST show how much room one checkpoint needs before the task is created. |
| C4 | A-CHK-1 MUST mark the files of a checkpoint as read-only. |
| C5 | A-CHK-1 MUST write the checkpoint's list, with the SHA-256 of each file, and set finished as the last step. |
| C6 | A-CHK-1 MUST complete or remove an unfinished checkpoint when its drive is next present, and MUST NOT offer it for restoring. |
| C7 | A-CHK-1 MUST record a file that changed while it was being copied or was in use as skipped, and list it. |
| C8 | No component MUST change or delete a finished checkpoint, except when the user deletes it. |
| C9 | A-CHK-1 MUST compare the needed room with the free room before it starts, and MUST NOT start when it does not fit. |
| V1 | After changing every original file, all fingerprints of an earlier checkpoint are unchanged. |

---

### R-CHK-002 — Repeating checkpoints

**Requires:** R-CHK-001

**Requirement.** Due checkpoints wait for the drive and are not made up for one by one.

**Rationale.** Three checkpoints of the same day are worth no more than one.

**Verification.** Core tests with a fake clock.

| | Statement |
|---|---|
| C1 | A-RUN-1 MUST save a checkpoint when the user asks and its places are present. |
| C2 | For a repeating task, A-RUN-1 MUST save one when a week, a month or three months have passed since the last finished one and both places are present. |
| C3 | A-RUN-1 MUST save one checkpoint, not several, when more than one period has passed. |
| C4 | A-RUN-1 MUST save a checkpoint only after waiting "same" and backup runs that involve its original have ended. |
| V1 | A laptop switched off for three months saves one checkpoint on return. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
| 0.2.0 | 2026-12-25 | Page created |
