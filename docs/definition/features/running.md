---
title: "Features: Running in the background and by hand"
def_version: 0.4.2
status: draft
updated: 2026-12-27
page_id: FEAT.RUN
---

# Features: Running in the background and by hand

### F-RUN-1 — Work quietly in the background

**Requires:** F-PLC-3

**Problem.** A backup that depends on remembering is a backup that stops.

**Change.** Set it up once and see it only when it matters.

**F-RUN-1.UC-1 — Forget about it**

**Actor:** the user.

**Precondition:** at least one automatic task.

**Goal:** be protected while doing other things.

**Outcome:** folders are kept up to date without attention.

| | Statement |
|---|---|
| G1 | Protection goes on without the user thinking about it. |
| C1 | BackSync starts with Windows and lives beside the clock. |
| C2 | Automatic tasks react to changes on both sides while everything is connected. |
| C3 | It speaks up only when it needs an answer, when something is wrong, or when a drive is finished. |
| C4 | While the battery is low, large copies that nobody asked for wait, unless the user has switched this off. |
| AC1 | Closing the window leaves BackSync working; ending it completely is a separate, explicit choice (UC-1). |
| AC2 | A file saved once on the laptop reaches a connected destination within one minute when comparing the two folders takes no more than 30 seconds and no larger work is ahead of it (UC-1). |
| AC3 | The icon beside the clock shows whether all is well, work is going on, or an answer is needed (UC-1). |
| AC4 | With nothing to copy, BackSync uses less than 1% of the processor, averaged over 10 minutes with full comparisons included, for 50,000 files on an internal disk (UC-1). |
| AC5 | On battery below 20%, a copy larger than 100 MB waits until the laptop is plugged in or charged; the other files are copied (UC-1). |

### F-RUN-2 — Run a task when I say so

**Requires:** F-MIR-1, F-BAK-1

**Problem.** Some copying is better done at a chosen moment.

**Change.** Automatic or by hand is a simple switch on each task, and "show me first" is always available.

**F-RUN-2.UC-1 — Update by hand**

**Actor:** the user.

**Precondition:** a task exists and its places are connected.

**Goal:** run it now, knowing what will happen.

**Outcome:** the task has run once.

| | Statement |
|---|---|
| G1 | The user decides when, for tasks that should not run by themselves. |
| C1 | Every task is either automatic or runs only on request, and this can be changed at any time. |
| C2 | Any task can also be started, paused and stopped by hand, and all runs that nobody asked for can be paused together. |
| C3 | Before a task is run by hand, the user can look at what it would do. |
| AC1 | A task set to run on request copies nothing until it is started (UC-1). |
| AC2 | The preview lists the files to be copied, replaced and removed, and changes nothing (UC-1). |
| AC3 | Stopping a running task leaves both sides usable, and the next run continues from there (UC-1). |
| AC4 | A pause of one task or of everything holds its automatic runs until it is ended, also after a restart, while runs the user starts still happen; after 24 hours of pausing everything BackSync reminds the user once (UC-1). |

### F-RUN-3 — Catch up after being away

**Requires:** F-MIR-1, F-BAK-1

**Problem.** Away from home there is no NAS and no backup drive; afterwards nobody remembers what was changed.

**Change.** On return BackSync compares each folder with its memory of the last sync and passes on what is different in both directions.

**F-RUN-3.UC-1 — Come home**

**Actor:** the user.

**Precondition:** files were edited while away.

**Goal:** have everything in step again.

**Outcome:** laptop, NAS and connected drive agree.

| | Statement |
|---|---|
| G1 | Coming home after a trip needs no thought. |
| C1 | Work done while the NAS or a drive was away is found and passed on when it is back. |
| C2 | Catching up looks at the files themselves, so nothing is missed because BackSync or the laptop was switched off. |
| C3 | Waiting tasks run in this order: keeping folders the same, then backups, then checkpoints, so that a backup receives what was just brought home. |
| AC1 | Files edited on the laptop during a trip reach the NAS and the connected backup drive on return through the tasks that run by themselves, without the user starting anything (UC-1). |
| AC2 | Files changed on the NAS during the trip reach the laptop in the same catch-up (UC-1). |
| AC3 | A file edited both on the trip and at home is not overwritten; the user is asked (UC-1). |
| AC4 | The user can see that BackSync is catching up, how far it is and when it is done (UC-1). |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.2 | 2026-12-27 | audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added |
| 0.2.0 | 2026-12-25 | Page created |
| 0.2.0 | 2026-12-25 | Page created |
