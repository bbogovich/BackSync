---
title: "Features: Setting up"
def_version: 0.4.2
status: draft
updated: 2026-12-27
page_id: FEAT.SET
---

# Features: Setting up

### F-SET-1 — Set up in plain language

**Requires:** F-PLC-1

**Problem.** Tools of this kind ask for technique ("mirror", "echo", "contribute") and punish a wrong guess with lost files.

**Change.** Three purposes with obvious names, each with one sentence on what happens when a file is deleted.

**F-SET-1.UC-1 — Set up a task**

**Actor:** the user.

**Precondition:** the folders can be reached.

**Goal:** the right protection for a folder.

**Outcome:** a task that does what its summary says.

| | Statement |
|---|---|
| G1 | A person without technical knowledge sets up the right kind of task the first time. |
| C1 | The user chooses by purpose, not by technique: keep two folders the same, keep a backup up to date, or save a checkpoint. |
| C2 | Each choice says what happens to deleted files, which is the difference that matters most. |
| C3 | Before a task is created, a summary says in full sentences what BackSync will do and what it will never do. |
| AC1 | Setting up any of the scenarios in SRC-1 needs no word from this list: sync direction, mirror, incremental, snapshot, UNC, volume, GUID, hash (UC-1). |
| AC2 | Folders that cannot work together are refused with the reason: one folder twice, a folder inside the other, a whole drive as destination, a folder that a backup and another task would both write to, or tasks that would pass changes on in a circle (UC-1). |
| AC3 | The summary names both folders, the direction, what happens to deleted files and when it runs (UC-1). |
| AC4 | Before the first run BackSync checks that there is enough room and that the drive can hold the largest files (UC-1). |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.2 | 2026-12-27 | audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added |
| 0.2.0 | 2026-12-25 | Page created |
| 0.2.0 | 2026-12-25 | Page created |
