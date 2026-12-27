---
title: "Requirements: Copying safely"
spec_version: 0.4.33
status: draft
updated: 2026-12-27
page_id: REQ.CPY
---

# Requirements: Copying safely

### R-CPY-001 — Copying a file safely

**Requirement.** Write beside, check, then rename. "Compare with what was written" means that the bytes are counted and fingerprinted on their way; reading the drive again is the job of the check in R-HLT-003. The program asks Windows to write the copy through to the drive before it is renamed.

The original is closed as soon as its last byte is read, before the copy is flushed, so a slow drive keeps nobody from saving it. A time of C4 that passes while another run is going on is made up for right after that run; a run the user asks for starts the three times anew. The room a run needs is the most it takes at any moment: an earlier version still counts while its new one is written, and afterwards too if it is set aside (R-CPY-002).

A power cut between setting the earlier version aside and the rename leaves the real name empty for the moment. The earlier version is then among the set-aside files, and the next run copies the file again.

**Rationale.** A rename within a folder either happens or does not. A half-written file under its real name would look like a change next time and spread.

**Verification.** Core tests with a destination that fails after any number of bytes.

| | Statement |
|---|---|
| C1 | A-COPY-1 MUST write a copy to a temporary name ending in `.backsync-part` in the destination folder, and give it the real name only when it is complete. |
| C2 | A-COPY-1 MUST flush the copy to the drive, and compare its size and the SHA-256 of the bytes read with what was written, before it gives the real name. |
| C3 | A-COPY-1 MUST give the copy the original's modified time, and record the time the destination then reports. |
| C4 | A-COPY-1 MUST skip a file that another program has open for writing, with the reason "in use", and MUST try again 1, 5 and 15 minutes after the end of the run that found it, and at each later run; not for a checkpoint, where another run is another full copy (R-CHK-001.C7). |
| C5 | A-COPY-1 MUST NOT keep the original from being opened or saved by other programs for longer than the reading takes. |
| C6 | A-COPY-1 MUST delete leftover `.backsync-part` files in the destination, and none in an original, at the start of a run. |
| C7 | A-COPY-1 MUST check the free room before a run and before each file, and keep 1 GB or 1% of the drive free, whichever is less. |
| C8 | A run whose plan needs more room at any moment than C7 allows MUST NOT copy anything, and MUST name the missing amount. |
| C9 | A file for which the room no longer suffices during a run MUST be skipped, with the reason "no room". |
| V1 | At no moment does a file under its real name hold incomplete contents. |

---

### R-CPY-002 — Setting files aside

**Requires:** R-CPY-001

**Requirement.** The set-aside files lie in the hidden folder of the place itself. Moving there takes no time and no extra room, because it is the same drive. The real folder still equals the other side exactly.

The records lie on the same drive as the files, so they are still there when BackSync is installed anew. A line without a file means nothing: it is written first, and a power cut may come between the two. Others can write to the drive too, therefore C8. When the user changes keepDays, the new number counts for files already set aside, except those that C3 names; switching it to 0 does not delete them early (C9).

**What a line does not say.** A line that an earlier version wrote does not say whether its keepDays stay as they are. Such a file may come from an answer, so it is kept for the longer of the stored and the present keepDays; the lines of a first match and of bringing a file back are known by their reason. A line without keepDays counts as 30 days. A file whose line has no time, or cannot be read, is not deleted.

The offer of C5 names how many files and how much, and says that it cannot be undone. It is not made when even all of them would not suffice.

**Rationale.** A live copy repeats a mistake within a minute. This gives a month to notice.

**Verification.** Core tests with a fake clock.

**What keeps to the task's days.** The confirmed first run of a backup (R-BAK-001.C7) and a large change that the user goes ahead with (R-SAF-002.C6) are runs like any other: what they replace or remove is kept for keepDays, and not at all with 0. The text shown before each says so.

| | Statement |
|---|---|
| C1 | A-COPY-1 MUST move each file it is about to replace or remove to `.backsync/removed/<date and time of the run>/<path>` of the same place, before it does so; the date and time are in UTC, written `yyyy-MM-dd HH-mm-ssZ`, with `-2`, `-3` and so on after them when the path is taken there. |
| C2 | A-COPY-1 MUST store with each set-aside file the time, the task, the reason, the keepDays that applied and whether they stay as they are (C3), as one line of JSON in `<date and time of the run>.jsonl` beside the folder, before it moves the file. |
| C3 | A-COPY-1 MUST delete set-aside files older than the task's keepDays once a day while the place is present, but not for a task that has not run on this computer yet (R-DAT-001.C6); for a file that an answer to a file question (R-SAF-001.C4), "Put them back" (R-SAF-002.C7), a first match (C10) or bringing a file back (C6) set aside, the keepDays stored with it, at least 30, count instead. |
| C4 | With keepDays 0, A-COPY-1 MUST remove and replace directly, except where C6, C10, R-SAF-001.C4 or "Put them back" (R-SAF-002.C7) keeps the file for 30 days, and A-UI-1 MUST warn when this is chosen. |
| C5 | When a drive lacks room, A-COPY-1 MUST NOT delete set-aside files before their time, and MUST offer this to the user when the oldest of them would make up for the missing room. |
| C6 | Bringing a file back MUST put it at its old path and set aside a present file of that name for at least 30 days, also with keepDays 0. |
| C7 | When a new version does not get the real name, A-COPY-1 MUST put the earlier one back. |
| C8 | A-COPY-1 MUST ignore a record whose path leads out of its folder, through a link, or to BackSync's own files. |
| C9 | When the task is gone, or its keepDays is 0 now, the keepDays stored with a set-aside file MUST count for C3. |
| C10 | A-COPY-1 MUST set aside what a first match (R-SYN-002) replaces and keep it for at least 30 days, also when keepDays is less. |
| V1 | No code path removes a user's file without passing through this requirement or keepDays 0. |

---

### R-CPY-003 — Names, sizes and formats

**Requires:** R-CPY-001

**Requirement.** What a destination cannot store is said in words, at setup if possible.

**Rationale.** A Mac may write the same letter in two ways, and may allow characters that Windows does not.

Names are judged by the rules of Windows wherever the destination is, because BackSync runs on Windows. The reason tells characters, invisible characters, names that Windows keeps for itself, such as "aux", and a space or full stop at the end apart. FAT and FAT32 are the formats with a limit.

A name that is at the destination already is evidently possible there (C8). A format that is not known is no limit (C10), because a copy that fails is reported, while a drive refused wrongly could never be used.

A change of only upper or lower case is not carried over (R-BAK-001.C6), and neither is one of only the Unicode form.

**Verification.** Tests of the planners and the engine with made-up places that follow the rules of Windows, and of the refusal at setup with the real store and a made-up format. No drive was formatted for them, and what a NAS answers is not known yet.

| | Statement |
|---|---|
| C1 | A-COPY-1 MUST skip a file whose name the destination does not allow, with a reason that says what to change. |
| C2 | A-COPY-1 MUST find out at setup whether a destination supports files of 4 GB or more, by the format for a drive and by asking Windows for a network place, and MUST accept NTFS and exFAT without a warning. |
| C3 | A-UI-1 MUST name the largest file when the destination cannot hold it, and MUST NOT let the task be created. |
| C4 | A-COPY-1 MUST compare names after bringing them to Unicode form C, and MUST keep the original's spelling when copying. |
| C5 | A file that later grows beyond the destination's limit MUST be skipped with its reason. |
| C6 | A new folder whose name the destination does not allow MUST be skipped with all that is in it. |
| C7 | A path skipped for its name or size MUST NOT be taken for deleted, in this run or a later one; an earlier version at the destination MUST stay. |
| C8 | What the destination holds already MUST keep its spelling there when it is replaced or something is copied into it, and its name MUST NOT be a reason to skip it. |
| C9 | Two names in one folder that are the same in Unicode form C, apart from upper and lower case, MUST both be left alone and reported. |
| C10 | A destination whose format is not known, and an original that is away at setup, MUST NOT prevent the task; C5 then applies. |
| C11 | A destination that cannot hold the largest file MUST be refused before anything is written to it. |
| V1 | A name with an umlaut written by a Mac is not copied again at each run. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.33 | 2026-12-27 | as built (#30): files to leave out and what happens when the list changes, the copy of the settings on each backup drive, loading it on a new computer, about and report |
| 0.4.26 | 2026-12-27 | as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed |
| 0.4.25 | 2026-12-27 | as built (#43): what an answer or 'Put them back' sets aside keeps its own days, 30 at least, and the texts say so |
| 0.4.24 | 2026-12-27 | audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded |
| 0.4.17 | 2026-12-26 | as built (#17): what the answer covers, when a first match asks and when it is completed, files against folders, and 30 days for what it replaces |
| 0.4.14 | 2026-12-26 | as built (#14): what is already at the destination keeps its name, skipped paths are never taken for deleted, and names and sizes have their own sentence |
| 0.4.6 | 2026-12-26 | as built (#6): retry times, room for a run, the names and records of set-aside files, putting an earlier version back, and the states of Home for skipped files and too little room |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.26 | 2026-12-27 | as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed |
| 0.4.25 | 2026-12-27 | as built (#43): what an answer or 'Put them back' sets aside keeps its own days, 30 at least, and the texts say so |
| 0.4.24 | 2026-12-27 | audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded |
| 0.4.17 | 2026-12-26 | as built (#17): what the answer covers, when a first match asks and when it is completed, files against folders, and 30 days for what it replaces |
| 0.4.14 | 2026-12-26 | as built (#14): what is already at the destination keeps its name, skipped paths are never taken for deleted, and names and sizes have their own sentence |
| 0.4.6 | 2026-12-26 | as built (#6): retry times, room for a run, the names and records of set-aside files, putting an earlier version back, and the states of Home for skipped files and too little room |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
