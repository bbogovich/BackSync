# Structure, words and rules

## Structure

### APP-1 One window beside the clock { #app-1 }

Five views, one level deep. Everything that needs an answer comes to Home, so the user never has to search for a problem.

| | Statement |
|---|---|
| V1 | Home: every task with its status, and anything that needs an answer (SCR-HOME-01) |
| V2 | Get files back: checkpoints and recently removed files (SCR-REST-01) |
| V3 | Drives and places: every known drive and network place, so far in a window of its own (SCR-PLACE-01) |
| V4 | History: what happened (SCR-HIST-01) |
| V5 | Settings (SCR-SET-01) |
| V6 | The icon beside the clock, with its menu and notifications (SCR-HOME-02) |
| W3 | a task on Home opens its details (SCR-TASK-01) in the same window, with Back at the top |
| W4 | a question opens as a dialog over the screen it was reached from, and is also listed on Home until it is answered |
| W1 | there is one main window, and "Drives and places" opens beside it until the app has its navigation; opening BackSync a second time brings the main window to the front |
| W2 | closing or minimising the window leaves the icon beside the clock; the app ends with "Stop BackSync" in the icon's menu, and when it is updated or removed (DLG-SET-03, DLG-SET-04) |
| W5 | started by Windows, and after an update, only the icon appears; the window opens by itself only when BackSync cannot work with its own data (SCR-HOME-01.S7) or found it damaged (SCR-HOME-01.S6) |

## Status

### ST-1 The words for a status { #st-1 }

These nine phrases are the only status words in the app. The overall status, on the icon beside the clock and at the top of Home, is the most serious status of any task that is not paused.

A task that is late or in trouble keeps that word while it is being updated. It turns green when the run has finished, not when it starts.

| | Statement |
|---|---|
| S1 | "Up to date" (green, tick): the last complete check found nothing left to do, and the date is within the reminder time |
| S2 | "Copying", "Checking" or, when a place has just come back, "Catching up" (blue, circling arrows): work is going on |
| S3 | "Away" (grey, moon): the place is not reachable and is not late |
| S4 | "Needs you" (blue, question mark): a question is waiting |
| S5 | "Late" (amber, triangle): the last success is older than the reminder time |
| S6 | "Problem" (red, cross): the last run could not finish or was stopped, the last success is older than twice the reminder time, or the status cannot be worked out |
| S7 | "No backup yet", or "Not updated yet" for two folders that are kept the same (amber, triangle): no run of the task has ever finished; one that finished with skipped files counts as finished |
| S8 | "Paused" (grey, two bars): the user paused this task or everything; one that has never finished stays S7 |
| S9 | "Up to date except 3 items" (amber, triangle): finished, but files or folders were skipped |
| T1 | S1 → S2 — a change is found or a run is started |
| T2 | S2 → S1 — the run finishes and nothing was skipped |
| T3 | S2 → S9 — the run finishes with skipped files |
| T4 | S1 → S3 — the place becomes unreachable |
| T5 | S3 → S5 — the reminder time passes |
| T6 | S5 → S1 — the place is back and a run has finished with nothing skipped; while it is going on the task stays late (V2) |
| T7 | S2 → S4 — a file or a large change needs an answer |
| T8 | S5 → S6 — twice the reminder time has passed |
| V1 | when several apply, the task shows the first of: S6, S4, S7, S5, S9, S2, S8, S3, S1 |
| T9 | S7 → S1 — the first run finishes and nothing was skipped |
| T10 | S2 → S6 — the run cannot finish, or is stopped |
| V2 | the order of V1 also holds while a run is going on, so that a run that hangs cannot hide that the task is late; the progress is then shown beside the status. Only S4 gives way to a run, because the run asks again |
| V3 | the status is worked out from what is stored and the clock, so it is the same after a restart |

## Rules for every screen

### UXR-GEN-001 Obvious words { #uxr-gen-001 }

If a word needs explaining, it is the wrong word.

| | Statement |
|---|---|
| C1 | Every visible text MUST use the words of the glossary and MUST NOT use: sync direction, mirror, incremental, snapshot, baseline, UNC, volume, GUID, hash. |
| C2 | A choice MUST be named by its purpose and MUST say in one sentence what happens to deleted files when that differs between the choices. |
| C3 | A button MUST name what it does ("Remove 340 files from the backup"), never only "OK" or "Yes". |
| V1 | A list of all texts contains none of the forbidden words, and no button is labelled "OK" or "Yes". |

### UXR-GEN-002 Never by colour alone { #uxr-gen-002 }

This also helps in bright sunlight and on poor screens.

| | Statement |
|---|---|
| C1 | Every status MUST be shown with an icon and a word as well as a colour. |
| C2 | Every control MUST be reachable with the keyboard and have a name for screen readers. |
| C3 | Text MUST stay readable in the Windows contrast themes and at 200% text size. |
| V1 | In a grey-scale picture of Home, each status can still be told apart. |

### UXR-GEN-003 Every problem comes with a next step { #uxr-gen-003 }

"The NAS did not accept the password. Open Drives and places and sign in again." is a message; "Error 1326" is not.

| | Statement |
|---|---|
| C1 | A message about a problem MUST say what happened, which folder or drive it concerns, and what the user can do. |
| C2 | An error number or a system text MUST appear only under "Technical details". |
| C3 | A place that is away MUST NOT be presented as an error. |
| V1 | Each message in the catalogue has the three parts. |

### UXR-GEN-004 Few notifications { #uxr-gen-004 }

An app that talks all day is an app that gets switched off.

| | Statement |
|---|---|
| C1 | BackSync MUST notify only when: a question is waiting, a backup is late or has a problem, a drive has been brought up to date after being away, a drive can be unplugged, everything has been paused for 24 hours, or a drive has not been checked for 6 months. |
| C2 | The same question or late backup MUST NOT be notified more than once a day. |
| C3 | Several questions that arise within one run MUST be combined into one notification. |
| C4 | Clicking a notification MUST open the question or place it is about. |
| C5 | A run that nobody started MUST NOT notify again of what is known: a held change, an open question or a problem is told as C2 says, however often the run is repeated. |
| V1 | A run with 12 files that have two versions gives one notification. |

### UXR-GEN-005 Say what will happen before it happens { #uxr-gen-005 }

Trust comes from being told beforehand.

| | Statement |
|---|---|
| C1 | Before the first run of a task, a summary MUST state in full sentences what will be copied, what happens to deleted files and what will never be done. |
| C2 | An action that removes files MUST state their number and where they can be brought back from. |
| V1 | The summary of each of the three purposes contains a sentence that starts with "BackSync will never". |

## Decisions

### UXD-1 Three purposes instead of nine kinds of sync { #uxd-1 }

The names were chosen to be understood without a manual.

| | Statement |
|---|---|
| D1 | the first question is "What do you want to do?" with three answers: keep two folders the same, keep a backup up to date, save a checkpoint |
| Y1 | the nine scenarios of the request differ in place and timing, which the later steps ask anyway; only the purpose decides what happens to the user's files |
| A1 | rejected: one entry per scenario — nine similar choices, most of them wrong for the user |
| A2 | rejected: a technical table of options as in rsync — the user would have to know the consequences |
