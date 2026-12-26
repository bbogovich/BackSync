---
id: R-SYN-001
title: Planning a two-way sync
status: active
version: 0.2.0
rev: 0
page: REQ.SYN
slot: reqs
order: 70
source: [F-MIR-1.C1, F-MIR-1.C3, F-MIR-1.AC1, F-MIR-1.AC2, F-MIR-1.AC4, F-MIR-1.AC5, F-SAF-1.AC5]
constrained_by: [A-CORE-1, M-FIL-1, ADR-3]
requires: [R-SCN-001]
hash: 598cba90a49d
---

C1: A-CORE-1 MUST call a file unchanged on a side when its size equals the baseline's and its time differs by at most 2 seconds from the baseline's time for that side.
C2: A-CORE-1 MUST plan to copy a file that is new or changed on exactly one side to the other side.
C3: A-CORE-1 MUST plan to remove a file from one side when it is in the baseline, is gone from the other side and is unchanged on this one.
C4: When a file is new or changed on both sides, A-CORE-1 MUST compare the contents, and MUST record it as agreed when they are equal.
C5: When a file is new or changed on both sides with different contents, or changed on one and gone from the other, A-CORE-1 MUST plan a question and no change to either.
C6: A-CORE-1 MUST NOT compare a time from one side with a time from the other, except in a first match (R-SYN-002) and to show or apply a choice the user made by date.
C7: A-CORE-1 MUST treat a file that has become a folder, or the reverse, as a question.
C8: A-CORE-1 MUST plan the removal of a folder only when it is in the baseline, is gone from the other side and holds nothing that stays.
C9: A-CORE-1 MUST treat paths that differ only in upper and lower case as the same path, and MUST report two such files on one side as skipped.
C10: A-CORE-1 MUST remove an entry from the baseline when the file is gone from both sides.
V1: For any pair of folders and any changes, a second run directly after a complete one plans nothing.
<!-- file: TC-1.md -->
---
id: TC-1
title: Every combination
verifies: [C2, C3, C5, C10]
---

For each pair of {unchanged, changed, new, gone} on the two sides that can occur, the planned action equals the table.
<!-- file: TC-2.md -->
---
id: TC-2
title: Clocks
verifies: [C1, C6]
---

Given a NAS whose clock is 3 years behind, when a file is edited there, then the edited version is copied to the laptop.
Given times that differ by 2 seconds on the same side, then the file is unchanged; by 3 seconds, changed.
<!-- file: TC-3.md -->
---
id: TC-3
title: Same contents on both sides
verifies: [C4]
---

Given the same new contents written on both sides at different times, then there is no question and no copy, and the baseline holds the file.
<!-- file: TC-4.md -->
---
id: TC-4
title: Folders, kinds and case
verifies: [C7, C8, C9]
---

Given a folder deleted on one side in which the other side has a new file, then the folder and the new file stay and the rest is removed.
Given a file replaced by a folder of the same name, then there is a question.
Given Notes.txt and notes.txt on a side that allows both, then both are reported as skipped and nothing is changed.
<!-- file: TC-5.md -->
---
id: TC-5
title: Random changes
verifies: [C2, C3, C8]
---

For 10,000 random cases with a fixed seed: after a run, both sides are equal apart from questions and skipped files; a second run plans nothing; and every version that disappeared is among the set-aside files.
<!-- file: prose.md -->
**Requirement.** Each side is compared with what it held when both sides last agreed. The table on the [home page](../index.md) shows the result for each case.

A renamed file appears as one removal and one new file. It is copied again under its new name; recognising renames is left for later.

**Rationale.** With a baseline, "new here" and "deleted there" are different things. Times are only compared with earlier times from the same side, so a wrong clock does no harm. Two seconds allow for file systems that store times coarsely.

**Verification.** A table-driven test for each combination, and a random test: many random changes on both sides, then a run, after which both sides agree apart from open questions.
