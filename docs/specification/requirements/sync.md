---
title: "Requirements: Two-way sync"
spec_version: 0.4.17
status: draft
updated: 2026-12-26
page_id: REQ.SYN
---

# Requirements: Two-way sync

### R-SYN-001 — Planning a two-way sync

**Requires:** R-SCN-001

**Requirement.** Each side is compared with what it held when both sides last agreed. The table on the [home page](../index.md) shows the result for each case.

A renamed file appears as one removal and one new file. It is copied again under its new name; recognising renames is left for later.

A folder that was deleted on one side stays on the other as long as something in it stays, also a file that BackSync leaves out, such as Thumbs.db.

**Rationale.** With a baseline, "new here" and "deleted there" are different things. Times are only compared with earlier times from the same side, so a wrong clock does no harm. Two seconds allow for file systems that store times coarsely.

**Verification.** A table-driven test for each combination, and a random test: many random changes on both sides, then a run, after which both sides agree apart from open questions.

| | Statement |
|---|---|
| C1 | A-CORE-1 MUST call a file unchanged on a side when its size equals the baseline's and its time differs by at most 2 seconds from the baseline's time for that side. |
| C2 | A-CORE-1 MUST plan to copy a file that is new or changed on exactly one side to the other side. |
| C3 | A-CORE-1 MUST plan to remove a file from one side when it is in the baseline, is gone from the other side and is unchanged on this one. |
| C4 | When a file is new or changed on both sides, A-CORE-1 MUST compare the contents, and MUST record it as agreed when they are equal. |
| C5 | When a file is new or changed on both sides with different contents, or changed on one and gone from the other, A-CORE-1 MUST plan a question and no change to either. |
| C6 | A-CORE-1 MUST NOT compare a time from one side with a time from the other, except in a first match (R-SYN-002) and to show or apply a choice the user made by date. |
| C7 | A-CORE-1 MUST treat a file that has become a folder, or the reverse, as a question. |
| C8 | A-CORE-1 MUST plan the removal of a folder only when it is in the baseline, is gone from the other side and holds nothing that stays. A new or changed file, a file in question, a skipped path and a file that is left out by its name (R-SCN-001.C3) all stay. |
| C9 | A-CORE-1 MUST treat paths that differ only in upper and lower case as the same path, and MUST report two such files or folders on one side as skipped, with nothing in them planned. |
| C10 | A-CORE-1 MUST remove an entry from the baseline when the file is gone from both sides. |
| V1 | For any pair of folders and any changes, a second run directly after a complete one plans nothing. |

---

### R-SYN-002 — The first match

**Requires:** R-SYN-001, R-CPY-002

**Requirement.** The first time, BackSync adds and asks but does not remove.

**Rationale.** The user's copies have drifted for years. A file missing on one side may have been deleted on purpose, but nothing records that. A file too many is a nuisance; a file too few may be a loss.

Reading everything over the network could take days on an old NAS, so files that agree in name, size and time are taken as the same.

The answer is about the versions the user saw. What changed after the comparison was not part of it, so it becomes a question.

What the choice replaces is kept for at least 30 days, whatever the task keeps otherwise (R-CPY-002), because the dialog promises it (DLG-SETUP-04.E3).

**Verification.** Core tests with small trees for each choice, with random trees, and with a run that is cut off before each change.

| | Statement |
|---|---|
| C1 | While a "same" link has no completed first match, A-CORE-1 MUST NOT plan any removal. |
| C2 | A-CORE-1 MUST count files with equal contents as the same, whatever their times, and MUST record them without copying. |
| C3 | A-CORE-1 MUST count files with equal path and size and times within 2 seconds as the same without reading them, and MUST read contents only when path and size are equal but the times are not. |
| C4 | A-UI-1 MUST show the number of equal files, of files on either side only and of files that differ, before anything is copied. |
| C5 | A-CORE-1 MUST apply one choice to all files that differ: the newer, the first side's, the second side's, both, or one by one. |
| C6 | With "the newer", A-CORE-1 MUST leave a file whose times differ by at most 2 seconds as a question. |
| C7 | With "both", A-CORE-1 MUST give the second side's version a name like "Budget (from NAS).xlsx", with the place's own name, and add a number when that name is taken; characters that Windows does not allow in a file name become hyphens. |
| C8 | With "one by one", A-CORE-1 MUST carry out everything else and open a question for each file that differs. |
| C9 | A-CORE-1 MUST start a first match again when the baseline is lost or its places were chosen anew. |
| C10 | When both sides hold files, a skipped path counting as one, A-CORE-1 MUST change nothing before there is an answer; when one side holds none, it needs no answer. |
| C11 | A-CORE-1 MUST apply the choice only to the versions that were counted (C4), and MUST leave a differing file that is new or changed since then as a question. |
| C12 | A-CORE-1 MUST count a first match as completed when every step was tried, also when files were skipped or are in question. |
| C13 | When a first match was stopped, was cut off or lacked room, A-CORE-1 MUST start it again without using the baseline it had recorded. |
| C14 | A-CORE-1 MUST leave a path that is a file on one side and a folder on the other as a question, with every choice. |
| V1 | After any first match the number of different file contents, set-aside files included, is not smaller than before. |

---

### R-SYN-003 — Carrying out a plan

**Requires:** R-SYN-001, R-CPY-001

**Requirement.** A run is a series of small steps that are each complete in themselves. It can end anywhere.

Between setting an earlier version aside and naming the new one, a file is missing for a moment. If the run ends there, the unfinished copy that is left beside it tells the next run that nobody deleted the file.

**Rationale.** Laptops are closed, drives pulled out and batteries empty.

**Verification.** A test ends the run after every possible step and compares the final states.

| | Statement |
|---|---|
| C1 | A-CORE-1 MUST check directly before each action that both files still have the size and time of the scan and that neither has become online-only, and MUST leave the path to the next run otherwise. |
| C2 | A-CORE-1 MUST update the baseline of a path only after the action on it has succeeded, and before the next action on that path. |
| C3 | A-CORE-1 MUST go on with the other files when one fails, and record the reason. |
| C4 | A-CORE-1 MUST stop within 2 seconds between files when asked, and discard an unfinished copy. |
| C5 | After an interruption of any kind, the next run MUST reach the same final state as an uninterrupted run. |
| C6 | A-CORE-1 MUST make folders before the files in them, and remove files before their folders. |
| C7 | When a run ended after an earlier version was set aside and before the new one had its name (R-CPY-001.C1), the next run MUST copy the file again and MUST NOT treat it as deleted. |
| V1 | A run that is ended by force after each single step, and then repeated, always ends in the same state. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.17 | 2026-12-26 | as built (#17): what the answer covers, when a first match asks and when it is completed, files against folders, and 30 days for what it replaces |
| 0.4.7 | 2026-12-26 | as built (#7): what keeps a folder, names that differ only in case, a file missing after a run was cut off, and files that became online-only |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.7 | 2026-12-26 | as built (#7): what keeps a folder, names that differ only in case, a file missing after a run was cut off, and files that became online-only |
| 0.2.0 | 2026-12-25 | Page created |
