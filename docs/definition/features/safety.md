---
title: "Features: Safety"
def_version: 0.4.3
status: draft
updated: 2026-12-27
page_id: FEAT.SAF
---

# Features: Safety

### F-SAF-1 — Ask when both versions changed

**Requires:** F-MIR-1, F-SAF-3

**Problem.** It will be rare, because one person edits in one place at a time, but guessing wrong would destroy work.

**Change.** That one file waits for an answer; nothing else does.

**F-SAF-1.UC-1 — Decide which version is right**

**Actor:** the user.

**Precondition:** a file was changed on both sides.

**Goal:** keep the right one, or both.

**Outcome:** both sides hold the chosen version.

| | Statement |
|---|---|
| G1 | BackSync never chooses between two edits of the same file. |
| C1 | When a file changed on both sides since the last sync, that file waits; all others go on. |
| C2 | A file changed on one side and deleted on the other is treated the same way. |
| C3 | The user is notified and chooses one version, or keeps both. |
| AC1 | While a file waits, neither version is changed or removed (UC-1). |
| AC2 | The user sees both versions with place, date and size, and can open each before choosing (UC-1). |
| AC3 | The version not chosen can be brought back for at least 30 days, also when setting aside is switched off (UC-1). |
| AC4 | The question stays visible until it is answered, also after a restart (UC-1). |
| AC5 | Two edits that produced the same contents raise no question (UC-1). |

### F-SAF-2 — Stop before a suspiciously large change

**Requires:** F-MIR-1, F-BAK-1

**Problem.** A perfect mirror copies perfect disasters: a folder dragged away by accident, a failing disk, ransomware.

**Change.** BackSync knows what a normal day looks like and asks when a day is not normal.

**F-SAF-2.UC-1 — Be asked about a large change**

**Actor:** the user.

**Precondition:** many files disappeared or changed at once.

**Goal:** find out whether it was intended.

**Outcome:** the change goes ahead, or the files are put back.

| | Statement |
|---|---|
| G1 | A disaster on one side does not spread to the other before anyone notices. |
| C1 | When a run would remove or replace an unusually large share of the files, it waits for the user. |
| C2 | The question says what would happen in numbers and names examples. |
| AC1 | Emptying the original folder of a 500-file backup removes nothing from the backup until the user agrees (UC-1). |
| AC2 | The user can go ahead, undo by putting the files back, or leave it waiting (UC-1). |
| AC3 | Ordinary work, up to 19 removed or replaced files in an hour, never triggers the question unless the folder is left empty (UC-1). |
| AC4 | A run waits when it would remove or replace, on one side, at least 20 files that are at least a quarter of the files both sides last agreed on, counting each file once over the runs of the last hour (UC-1). |
| N1 | Not in the request; added by the analysis. An exact copy repeats accidental deletions and the damage done by ransomware. |
| N2 | Removals spread over many hours that stay below the numbers of AC4 in every hour are not asked about; the files are still set aside (F-SAF-3) unless that is switched off. |

### F-SAF-3 — Bring back recently replaced or removed files

**Requires:** F-MIR-1, F-BAK-1

**Problem.** Live backup and mirroring repeat mistakes within a minute.

**Change.** A wastebasket for everything BackSync itself removes or replaces.

**F-SAF-3.UC-1 — Undo a deletion that was copied**

**Actor:** the user.

**Precondition:** the file was removed less than 30 days ago.

**Goal:** have it back.

**Outcome:** the file is back in its folder.

| | Statement |
|---|---|
| G1 | What a sync or a backup replaced or removed can be undone for a while. |
| C1 | BackSync sets aside each file it replaces or removes, on the same drive, for 30 days by default. |
| C2 | Set-aside files stay out of the way of the real folder. |
| AC1 | A file removed from a backup yesterday can be put back today (UC-1). |
| AC2 | Files set aside longer than the chosen time are deleted without questions, within a day while their place is connected (UC-1). |
| AC3 | The time can be 7, 30 or 90 days per task, or setting aside switched off, with a plain warning (UC-1). |
| AC4 | What is replaced or removed by the first match of two folders kept the same, by an answer about a file, by putting files back or by bringing a file back is kept for at least 30 days, whatever the task's setting; the first run of a backup and a large change you go ahead with follow the task's setting (UC-1). |
| N1 | Not in the request; added by the analysis. The backup folder itself still equals the original exactly; set-aside files are kept apart from it. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.3 | 2026-12-27 | audit (#35): the 30-day minimum does not cover a backup's first run or an agreed large change |
| 0.4.2 | 2026-12-27 | audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.2 | 2026-12-27 | audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added |
| 0.2.0 | 2026-12-25 | Page created |
