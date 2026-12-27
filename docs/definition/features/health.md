---
title: "Features: Status, history and checks"
def_version: 0.4.2
status: draft
updated: 2026-12-27
page_id: FEAT.HLT
---

# Features: Status, history and checks

### F-HLT-1 — Know that I am protected

**Requires:** F-BAK-1

**Problem.** The NAS's own backup was set to run every night and had not run for nearly four years. It failed silently, which is the worst way for a backup to fail.

**Change.** Silence never means success. BackSync measures the time since the last finished, checked run and gets louder as it grows.

**F-HLT-1.UC-1 — See at a glance whether all is well**

**Actor:** the user.

**Precondition:** at least one task.

**Goal:** know whether the files are safe today.

**Outcome:** a clear yes, or a clear next step.

| | Statement |
|---|---|
| G1 | A backup can never again stop for four years without anyone noticing. |
| C1 | Each task and each drive shows when it last finished successfully. |
| C2 | When that is longer ago than the reminder time, BackSync says so, once a day, until it is solved. |
| C3 | "Up to date" is said only after a complete check; skipped files are named. |
| AC1 | A backup drive not brought up to date within its reminder time, 7 days unless changed, turns the overall status to a warning, and after twice that time to a problem (UC-1). |
| AC2 | The warning says which folder, which drive, how long ago, and what to do (UC-1). |
| AC3 | A run that skipped files never counts as fully successful, and its skipped files and reasons can be read (UC-1). |
| AC4 | A backup that has never finished is shown as "no backup yet", never as in order (UC-1). |

### F-HLT-2 — See what happened and check a backup

**Requires:** F-HLT-1

**Problem.** Drives fail slowly, and a copy that cannot be read is not a backup.

**Change.** A readable history and a "check this backup" that reads every file.

**F-HLT-2.UC-1 — Find out what happened to a file**

**Actor:** the user.

**Precondition:** the file was handled in the last 90 days.

**Goal:** learn when and why it changed.

**Outcome:** the entry is found by name.

**F-HLT-2.UC-2 — Check that a backup can be read**

**Actor:** the user.

**Precondition:** the drive is connected.

**Goal:** trust the drive.

**Outcome:** a statement that all files are fine, or a list of those that are not.

| | Statement |
|---|---|
| G1 | The user can find out what BackSync did, and prove that a backup is readable. |
| C1 | Every run is recorded in plain sentences with its numbers and its problems. |
| C2 | A backup can be checked by reading it again and comparing it with what was written. |
| AC1 | The history answers "what happened to this file?" for the last 90 days (UC-1). |
| AC2 | A check names every file that is missing, damaged or unreadable, or says that all are fine (UC-2). |
| AC3 | A user who has not checked a backup for 6 months is reminded once (UC-2). |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.2 | 2026-12-27 | audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added |
| 0.2.0 | 2026-12-25 | Page created |
| 0.2.0 | 2026-12-25 | Page created |
