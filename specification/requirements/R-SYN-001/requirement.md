---
id: R-SYN-001
title: Planning a two-way sync
status: active
version: 0.4.7
rev: 1
page: REQ.SYN
slot: reqs
order: 70
source: [F-MIR-1.C1, F-MIR-1.C3, F-MIR-1.AC1, F-MIR-1.AC2, F-MIR-1.AC4, F-MIR-1.AC5, F-SAF-1.AC5]
constrained_by: [A-CORE-1, M-FIL-1, ADR-3]
requires: [R-SCN-001]
hash: 00834deeee19
refs: [A-CORE-1, R-SCN-001, R-SYN-002]
pins: [specification@0.4.24]
---

C1: A-CORE-1 MUST call a file unchanged on a side when its size equals the baseline's and its time differs by at most 2 seconds from the baseline's time for that side.
C2: A-CORE-1 MUST plan to copy a file that is new or changed on exactly one side to the other side.
C3: A-CORE-1 MUST plan to remove a file from one side when it is in the baseline, is gone from the other side and is unchanged on this one.
C4: When a file is new or changed on both sides, A-CORE-1 MUST compare the contents, and MUST record it as agreed when they are equal.
C5: When a file is new or changed on both sides with different contents, or changed on one and gone from the other, A-CORE-1 MUST plan a question and no change to either.
C6: A-CORE-1 MUST NOT compare a time from one side with a time from the other, except in a first match (R-SYN-002) and to show or apply a choice the user made by date.
C7: A-CORE-1 MUST treat a file that has become a folder, or the reverse, as a question.
C8: A-CORE-1 MUST plan the removal of a folder only when it is in the baseline, is gone from the other side and holds nothing that stays. A new or changed file, a file in question, a skipped path and a file that is left out by its name (R-SCN-001.C3) all stay.
C9: A-CORE-1 MUST treat paths that differ only in upper and lower case as the same path, and MUST report two such files or folders on one side as skipped, with nothing in them planned.
C10: A-CORE-1 MUST remove an entry from the baseline when the file is gone from both sides.
V1: For any pair of folders and any changes, a second run directly after a complete one plans nothing.
