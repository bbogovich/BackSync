---
title: "Features: Checkpoints"
def_version: 0.3.0
status: draft
updated: 2026-12-25
page_id: FEAT.CHK
---

# Features: Checkpoints

### F-CHK-1 — Save a checkpoint

**Requires:** F-PLC-1, F-PLC-3

**Problem.** A backup that is always up to date cannot answer "what did this look like in March?".

**Change.** A checkpoint is a dated copy that nothing touches again. It is the only protection here against a mistake that is noticed late.

**F-CHK-1.UC-1 — Freeze a folder before a big change**

**Actor:** the user.

**Precondition:** the drive is connected.

**Goal:** be able to return to today's files.

**Outcome:** a complete dated copy exists.

| | Statement |
|---|---|
| G1 | Freeze a folder as it is at one moment, to go back to later. |
| C1 | A checkpoint is a complete picture of a folder at a date and time and never changes afterwards. |
| C2 | Checkpoints are saved on demand, or by a repeating reminder such as once a month when the drive is connected. |
| C3 | Each checkpoint has its own copy of every file, so damage to one checkpoint cannot reach another. |
| C4 | Only the user deletes checkpoints. |
| AC1 | Changing or deleting the original afterwards changes nothing in the checkpoint (UC-1). |
| AC2 | Every checkpoint opens in File Explorer as an ordinary folder with all of its files (UC-1). |
| AC3 | The user is told beforehand how much room each checkpoint needs (UC-1). |
| AC4 | A checkpoint that was interrupted is never shown as complete (UC-1). |
| AC5 | When room runs out the user is told; no checkpoint is deleted to make room (UC-1). |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
| 0.2.0 | 2026-12-25 | Page created |
