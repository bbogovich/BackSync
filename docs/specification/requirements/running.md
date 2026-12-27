---
title: "Requirements: Running"
spec_version: 0.4.36
status: draft
updated: 2026-12-27
page_id: REQ.RUN
---

# Requirements: Running

### R-RUN-001 — In the background

**Requirement.** The app is there from sign-in to sign-out and is not in the way.

**Rationale.** A user who closes a window does not mean to end the protection.

The entry that Windows keeps for the user is the only memory of "Start with Windows". So the setting cannot say "on" while nothing starts.
Windows has a switch of its own for the same thing. Who has used it there finds it respected here, and is shown the way back to it.

**Verification.** Core tests for the battery rule and, with a made-up Windows, for the start; the rest by hand on Windows, with a measurement.

| | Statement |
|---|---|
| C1 | The installed A-UI-1 MUST start with Windows for the current user, from the first installation on and unless this is switched off, without opening its window unless its own data is damaged or cannot be used. |
| C2 | Closing or minimising the window MUST leave the app running with its icon beside the clock. |
| C3 | A-UI-1 MUST end the app only by "Stop BackSync", when Windows ends the session or for an update or removal (R-RUN-004), and MUST let the current file finish or discard it. |
| C4 | Starting BackSync a second time MUST show the window of the running one. |
| C5 | With nothing to copy, BackSync MUST use less than 1% of the processor averaged over 10 minutes, full scans included, for 50,000 files on an internal disk. |
| C6 | BackSync MUST put off copies larger than 100 MB while the laptop runs on battery below 20%, unless this is switched off or the user started the run; the other files of the run are copied, except in a checkpoint, which is put off as a whole (R-CHK-002.C6), and the link is run again when the laptop is plugged in, charged to 20% or the setting is switched off. |
| C7 | BackSync MUST put the icon back when Windows restarts its taskbar. |
| C8 | A-UI-1 MUST show whether Windows really starts it, and MUST NOT change what the user has switched off in the settings of Windows. |
| C9 | BackSync MUST NOT let a start or an update switch starting with Windows on again. |
| C10 | A BackSync that is not installed MUST NOT write what Windows starts, and A-UI-1 MUST tell the user when that leads to a program that is not there. |
| V1 | After signing in, the icon is there and no window has opened. |

---

### R-RUN-002 — What runs and when

**Requires:** R-SCN-002, R-SYN-003, R-BAK-001

**Requirement.** First agree, then back up, then freeze.

**Rationale.** If the backup ran first, it would hold files that change a minute later. Two runs on one drive would only slow each other.

**Verification.** Core tests with fake runs and a fake clock.

A pause is a promise about what BackSync does by itself. It does not refuse what the user asks for, because a user who clicks "Update now" during a pause means it.

The limits for large changes add up the runs of one hour (R-SAF-002), whoever started them. A deletion that is slower than that is carried out without a question; each file is still set aside for the days of the task (R-CPY-002).

| | Statement |
|---|---|
| C1 | A-RUN-1 MUST start automatic links by itself, and links on request only when the user asks; repeating the rest of a run for files that were in use (R-CPY-001.C4) counts as asked. |
| C2 | When several links are waiting, A-RUN-1 MUST run "same" links first, then backups, then checkpoints. |
| C3 | A-RUN-1 MUST NOT run two links at the same time that share a drive or a network place, nor two of one task, nor two of which one writes a folder that the other uses; it MAY run others together. |
| C4 | A-RUN-1 MUST start the first full scan within 10 seconds of a place's arrival. |
| C5 | A run started by the user MUST go before waiting automatic ones, without interrupting a run in progress; when the user starts several tasks together, no automatic run comes between them. |
| C6 | "Pause everything", and a pause of one task, MUST each hold automatic starts until it is ended, also over a restart; a run in progress is finished, and runs the user starts go on. A-RUN-1 MUST remind the user of "Pause everything" once, after 24 hours. |
| C7 | A-RUN-1 MUST report progress at least once a second, with files and bytes done and to do. |
| C8 | A-RUN-1 MUST keep the computer from going to sleep by itself during a run when it is on mains power. |
| C9 | A-RUN-1 MUST NOT answer or skip a question: a link whose first match waits for the user (R-BAK-001.C7, R-SYN-002) starts only by the answer or by the user, and a link held for a large change (R-SAF-002) runs again only when A-SCAN-1 finds it due, and is held again. |
| C10 | A-RUN-1 MUST NOT start a run on a drive that is being released or was released to be unplugged (R-PLC-004), nor on a place that is away; the link is due again when the place is back. |
| C11 | A-RUN-1 MUST wait 2 seconds after a link becomes due, so that places which arrive together are run in the order of C2, and 10 seconds after a run that could not start; such a run holds up no other. |
| C12 | Removing a task MUST stop its run and remove what BackSync remembers of it, and MUST NOT change, move or remove a file of the user, a marker or a set-aside file on either side. |
| V1 | After a trip the backup drive holds the versions that the "same" run produced. |

---

### R-RUN-003 — Show me first

**Requires:** R-SYN-001, R-BAK-001

**Requirement.** The preview is the real plan, only not carried out.

**Rationale.** A separate estimate would sooner or later differ from what happens.

**Verification.** Core test over random cases.

| | Statement |
|---|---|
| C1 | A-CORE-1 MUST make a preview with the same planner as a run, and MUST NOT write to any place or change the baseline. |
| C2 | A-UI-1 MUST show the number of files to be copied, replaced, removed, asked about and skipped, and the list. |
| C3 | A run started from a preview MUST scan and plan again. |
| C4 | What a run would ask before it changes anything MUST be shown as a question, and its files MUST NOT be counted as copied, replaced or removed. A preview, and a run started from it, MUST NOT count as an answer. |
| C5 | After the first match a preview MUST NOT read the contents of files; what only the run can find out by reading MUST be shown as not known yet. |
| C6 | A preview MUST give way to a run that waits for its folders or their drives, and end when a drive is to be unplugged or the user stops it. |
| V1 | A preview followed at once by a run gives the same actions. |

---

### R-RUN-004 — Installing, updating and removing

**Requires:** R-RUN-001, R-DAT-001

**Requirement.** The program comes, changes and goes without an administrator, and what it keeps safe stays.

**Rationale.** A user removes a program and not the backups. So the dialog says what stays, and that nothing is copied any more. Settings and history stay unless asked otherwise, because someone who installs BackSync again expects the same tasks.

An older version never replaces a newer one, because it could not read the newer data (R-DAT-001.C8). The data moves to a newer layout at the first start of the new version.

**Verification.** On real folders with a made-up Windows; by hand on Windows for the registry, the Start menu, the deletion of the running program and the warnings.

| | Statement |
|---|---|
| C1 | A-UI-1 MUST install BackSync for the signed-in user without administrator rights, from a folder that contains .NET, only when every file on that folder's list is there. |
| C2 | An installation MUST copy the new version completely beside the installed one before it changes anything, and until then the installed one MUST go on working. |
| C3 | An update MUST ask a running BackSync to end as "Stop BackSync" does (R-RUN-001.C3), and MUST NOT end it by force; when it has not ended after a minute, nothing is changed. |
| C4 | An update that fails MUST leave the installed version, its entries in Windows and its data as they were. |
| C5 | A-UI-1 MUST NOT replace a newer version with an older one. |
| C6 | Installing, updating and removing BackSync MUST NOT touch the user's files, backups, checkpoints, files that were set aside or the markers in the backup folders, and before a removal A-UI-1 MUST say that no backup runs any more. |
| C7 | A removal MUST take away the program, its link in the Start menu, its entry in the list of installed apps and what Windows starts, and MUST keep settings and history unless the user chooses to delete them. |
| C8 | The program's folder MUST NOT contain the data of BackSync, and a removal or update MUST NOT delete a file there that is not on the list of the program. |
| C9 | After an update BackSync MUST be running again if it ran before. |
| V1 | After a removal the backup on the drive has the same files as before. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.36 | 2026-12-27 | TC-2 names its tests (#44); no clause and no behaviour changes |
| 0.4.35 | 2026-12-27 | as built (#45): a test case for the rest of a run on request while a place is away |
| 0.4.34 | 2026-12-27 | New R-RUN-004: Installing, updating and removing; as built (#31): BackSync installs, updates and removes itself for one user, and starts with Windows |
| 0.4.32 | 2026-12-27 | as built (#29): what the preview asks first, what it cannot know, when it gives way; not offered for checkpoints |
| 0.4.27 | 2026-12-27 | as built (#24): checkpoints repeat every week, month or three months; pace after a failure, low battery, reminder |
| 0.4.24 | 2026-12-27 | audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded |
| 0.4.23 | 2026-12-26 | as built (#22): runs start by themselves, the pause, the page of a task and the switch for the battery |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.35 | 2026-12-27 | as built (#45): a test case for the rest of a run on request while a place is away |
| 0.4.34 | 2026-12-27 | New R-RUN-004: Installing, updating and removing; as built (#31): BackSync installs, updates and removes itself for one user, and starts with Windows |
| 0.4.32 | 2026-12-27 | as built (#29): what the preview asks first, what it cannot know, when it gives way; not offered for checkpoints |
| 0.4.27 | 2026-12-27 | as built (#24): checkpoints repeat every week, month or three months; pace after a failure, low battery, reminder |
| 0.4.24 | 2026-12-27 | audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded |
| 0.4.23 | 2026-12-26 | as built (#22): runs start by themselves, the pause, the page of a task and the switch for the battery |
| 0.2.0 | 2026-12-25 | Page created |
