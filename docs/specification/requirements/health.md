---
title: "Requirements: Status, history and checks"
spec_version: 0.4.31
status: draft
updated: 2026-12-27
page_id: REQ.HLT
---

# Requirements: Status, history and checks

### R-HLT-001 — Status and lateness

**Requires:** R-SYN-003

**Requirement.** Status comes from dates and results and is worked out anew each time. If the copying stops for any reason at all, the status ages and turns by itself.

**Rationale.** This is the lesson of the NAS. A success that is merely assumed is worse than an honest warning.

A file that is always in use, such as a mail archive, keeps a task from being fully successful. The user can close the program or leave the file out by name.

Nobody is reminded of a checkpoint that is saved only on request. DLG-SETUP-03.S1 asks for no reminder time, so that of a repeating one follows from its period: there is a week to connect the drive, and longer months are not reminded too early.

A checkpoint that keeps failing is tried again each day (R-CHK-002.C5). The user is told beside the clock when it begins to fail, and not again until one has been saved in between; the card keeps saying it, and the reminder of C6 comes in addition once it is late.

A run that hangs looks like work, so it does not hide the age of the last success (C8). A folder on a network may never answer; the clock counts all the same (C9).

**Verification.** Tests of the core, the store and the presentation with a fake clock. That Windows shows the notification has to be looked at.

| | Statement |
|---|---|
| C1 | A-HLT-1 MUST work out the status of each link from its last run, its last success, open questions, the presence of its places and the clock, as ST-1 says. |
| C2 | A run MUST count as a success only when it followed a full scan of both sides, reached its end, and left no file skipped or in question; a finished checkpoint counts also when it lacks files. |
| C3 | A link MUST be late when its last success, or its creation when there was none, is longer ago than remindDays, and in trouble at twice that time; the link of a checkpoint that is saved only on request has no remindDays and is never late, and that of a repeating one has a week more than its period: 14, 38 or 99 days. |
| C4 | The overall status MUST be the most serious status of any link that is not paused. |
| C5 | A-HLT-1 MUST work out the status at least once an hour, and after start and sleep. |
| C6 | A-UI-1 MUST notify the user of a late link once a day while it is late, naming the folder, the drive, the age and the next step. |
| C7 | Files that BackSync leaves out on purpose by a pattern MUST NOT count as skipped; online-only files, names that are not allowed and files in use MUST. |
| C8 | A run that is going on MUST NOT hide that its link is late, in trouble or without a backup. |
| C9 | A-HLT-1 MUST go on working out the status while looking for a place does not come to an end. |
| C10 | The time of the last notification MUST be stored, so that a restart does not repeat it within a day. |
| C11 | A link whose facts cannot be read, or whose run ended with an unexpected error, MUST be shown as a problem. |
| V1 | With all runs disabled, the status of a green link turns to late by itself. |

---

### R-HLT-002 — History

**Requires:** R-SYN-003

**Requirement.** The history answers "what happened to my file?".

**Rationale.** It is for the user first and for a helper second. The saved file contains file names, so it is made only when asked for.

**All names are kept.** There is no limit to the files of one entry. A run of 50,000 files adds about 4 MB, for 90 days.
A file that is left as it is run after run is stored once for all of them.

**Status is not history.** The status, the reminders and the dates of checkpoints follow from the last runs of a link. A task that has not run
for years must still say so, so C3 never deletes these.

**Limits.** After a power cut between the change of a file and the note of it, that one file can lack its note. A drive that leaves and comes back while
BackSync is not running is not noticed.

**Verification.** Core, store and presentation tests, one of them for speed.

| | Statement |
|---|---|
| C1 | A-HLT-1 MUST record each run with its numbers, and each file copied, replaced, removed, skipped or asked about; of a checkpoint only the files that were left out, because it has its own list of the others. |
| C2 | A-HLT-1 MUST record arrivals and departures of drives and of computers on the network, answers, large changes that were put back, and files that the user got back, also when that was undone. |
| C3 | A-HLT-1 MUST keep entries for 90 days and then delete them, with the results of runs of that age; the last run and the last finished run of each link, and its last success, MUST stay whatever their age. |
| C4 | A-HLT-1 MUST find files by part of their name within 2 seconds among 500,000 entries. |
| C5 | Entries MUST be shown as sentences in the words of the glossary; runs that found nothing to do MUST be left out of the list, also when they only left the same files as they are, for the same reasons, as the run listed before them. |
| C6 | "Save as a file" MUST write the entries shown as plain text, and nothing else. |
| C7 | The files that an entry names MUST be those that were changed, also when a run was stopped or cut off; a run that was cut off is listed as stopped. |
| C8 | A failure to write the history MUST NOT end a run. |
| V1 | The full story of one file can be read from the search result. |

---

### R-HLT-003 — Checking a drive

**Requires:** R-CHK-001, R-HLT-002

**Requirement.** The check reads what was written, all of it.

**Rationale.** A drive can lose data without any message. Comparing names and dates would not notice.

**Limit.** The files are read as any program reads them, so Windows can answer from its memory for files that were copied or read shortly before. Such a read does not show what is on the drive. The page says so.

**Verification.** Store tests on real files: a changed byte with the same date, a missing file, a drive that goes away, a stop and a restart, a run that needs the drive, and "Copy them again" with changed and damaged originals. Nothing was tried on Windows.

| | Statement |
|---|---|
| C1 | A-HLT-1 MUST read every file of the live backups and checkpoints on a drive or network place and compare its SHA-256 with the stored one; folders that are kept the same are no live backup and are not read. |
| C2 | A-HLT-1 MUST show its progress in files and bytes, and the date of the last complete check. |
| C3 | A-HLT-1 MUST report each file that is missing, unreadable or different, or the number of files that are fine. |
| C4 | A check MUST be possible to stop, and MUST go on from there later, also after a restart; it never goes on by itself. |
| C5 | "Copy them again" MUST replace damaged files of a live backup from the original, when that is unchanged since; damaged files of a checkpoint MUST only be named. |
| C6 | A-UI-1 MUST remind the user once when a drive has not been checked for 6 months, counted from the start of the last complete check or, when there is none, from its first backup or checkpoint task; also when it is away, and not again until it has been checked. |
| C7 | A check MUST give way to runs and restores that need the drive. |
| C8 | For a file of a live backup without a stored SHA-256, A-HLT-1 MUST compare the contents with the original when that is present and unchanged, and store the result. |
| C9 | A file of a live backup whose size or time is not what the last run left, that is open, changes while it is read or is not stored on the drive, MUST be counted as not compared, never as damaged; files that BackSync did not put there are ignored. A file of a checkpoint that differs from its list in any way is damaged. |
| C10 | When the drive or network place is gone, the check MUST end where it was, with nothing named for what it could not read; a file counts as unreadable only after two attempts with the place still there. |
| C11 | The last complete check MUST have a start and an end, and both are shown when they are more than a day apart; files that were added to a part already read are left to the next check, and the findings stay until they are copied again, their backup or checkpoint is gone, or a new check begins. |
| C12 | "Copy them again" MUST copy only when the original has the size, the time and the SHA-256 of the last run and the copy is still the damaged one; it sets the damaged file aside (R-CPY-002), compares the copy before it gets the name, and tells each file that it left with the reason. A file without a stored SHA-256 that differs from its original is only named, because it is not known which of the two is right. |
| C13 | To give way, a check MUST finish the file it reads, or give it up after 10 seconds, once for each file; it reads at least one file at each turn. "Unplug" ends it after the present file, and it can be continued later. |
| C14 | Except for C12 and the stored SHA-256 of C8, a check MUST change nothing on the drive or in the originals. |
| C15 | Its position MUST be saved at most every 5 seconds and at its end; a check keeps the computer awake only while it reads and only on mains power. |
| V1 | Changing one byte of a backed-up file on the drive, without changing its date, is found. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.31 | 2026-12-27 | as built (#28): checking a drive, what counts as damaged, copying again, giving way, the reminder |
| 0.4.30 | 2026-12-27 | as built (#27): the history, its entries, the names it keeps and what is never deleted |
| 0.4.27 | 2026-12-27 | as built (#24): checkpoints repeat every week, month or three months; pace after a failure, low battery, reminder |
| 0.4.26 | 2026-12-27 | as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed |
| 0.4.9 | 2026-12-26 | as built (#9): the status is worked out from stored facts and the clock, also during a run and after a restart; a late backup is named and notified |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.30 | 2026-12-27 | as built (#27): the history, its entries, the names it keeps and what is never deleted |
| 0.4.27 | 2026-12-27 | as built (#24): checkpoints repeat every week, month or three months; pace after a failure, low battery, reminder |
| 0.4.26 | 2026-12-27 | as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed |
| 0.4.9 | 2026-12-26 | as built (#9): the status is worked out from stored facts and the clock, also during a run and after a restart; a late backup is named and notified |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
