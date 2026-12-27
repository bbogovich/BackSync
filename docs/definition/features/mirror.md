---
title: "Features: Keeping folders the same"
def_version: 0.4.2
status: draft
updated: 2026-12-27
page_id: FEAT.MIR
---

# Features: Keeping folders the same

### F-MIR-1 — Keep two folders the same

**Requires:** F-PLC-1, F-PLC-3

**Problem.** The same files are kept on the laptop and the NAS, edited in one or the other, and the copies drift apart.

**Change.** Two folders become one set of files kept in two places. BackSync remembers what both held when they last agreed. That memory is what lets it tell "new here" from "deleted there", which a plain comparison of two folders cannot do.

**F-MIR-1.UC-1 — Work in either folder**

**Actor:** the user.

**Precondition:** the two folders have been matched once.

**Goal:** always find the current files, on whichever side.

**Outcome:** both folders hold the same files.

| | Statement |
|---|---|
| G1 | Work in either of two folders and find the same files in both. |
| C1 | A new, changed, renamed or deleted file in either folder is repeated in the other. |
| C2 | It works between any two kinds of place: laptop and laptop, laptop and NAS, laptop and USB drive, NAS and USB drive. |
| C3 | What changed is judged against what both folders held after the last sync, never by which file looks newer. |
| C4 | A file that a sync replaces or deletes is kept for a while in case it was a mistake (F-SAF-3). |
| AC1 | For a task that runs by itself, a file saved in folder A appears in folder B, and a file saved in B appears in A, without the user doing anything (UC-1). |
| AC2 | A file deleted in one folder is removed from the other (UC-1). |
| AC3 | A change made straight on the NAS, by another computer, reaches the laptop within 20 minutes when comparing the two folders takes no more than 90 seconds (UC-1). |
| AC4 | Changes made in both folders while they were apart are exchanged when they meet, file by file (UC-1). |
| AC5 | A wrong clock on the NAS or another computer never makes an old version win (UC-1). |

### F-MIR-2 — Match two folders that have already drifted apart

**Requires:** F-MIR-1, F-SAF-3

**Problem.** The first sync is the dangerous one. There is no memory yet of what the folders used to agree on, so a file missing on one side may be new or may have been deleted, and nobody can tell.

**Change.** BackSync never guesses: it adds, it does not delete, and it asks about files that differ. A file deleted long ago on one side may come back; that is the price of not losing anything.

**F-MIR-2.UC-1 — Bring two old copies together**

**Actor:** the user.

**Precondition:** both folders contain files.

**Goal:** one agreed set of files on both sides.

**Outcome:** both folders match, and no version is lost.

| | Statement |
|---|---|
| G1 | Folders that have been copied by hand for years can be brought together without losing a version. |
| C1 | The first time, nothing is ever deleted: a file that exists on one side only is copied to the other. |
| C2 | Files that differ are listed, with a choice for all of them or one by one. |
| C3 | The user sees what will happen, in numbers, before anything is copied. |
| AC1 | Identical files on both sides are recognised by their contents and not copied again, even when their dates differ (UC-1). |
| AC2 | Before the first sync the user is shown how many files will be copied each way and how many differ (UC-1). |
| AC3 | For files that differ the user can keep the newer one everywhere, keep one side everywhere, keep both, or decide one by one (UC-1). |
| AC4 | Every version that is not kept can still be brought back for at least 30 days, also when setting aside is switched off (UC-1). |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.2 | 2026-12-27 | audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added |
| 0.2.0 | 2026-12-25 | Page created |
| 0.2.0 | 2026-12-25 | Page created |
