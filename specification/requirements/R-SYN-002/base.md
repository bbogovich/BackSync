---
id: R-SYN-002
title: The first match
status: active
version: 0.2.0
rev: 0
page: REQ.SYN
slot: reqs
order: 80
source: [F-MIR-2.C1, F-MIR-2.C2, F-MIR-2.C3, F-MIR-2.AC1, F-MIR-2.AC2, F-MIR-2.AC3, F-MIR-2.AC4]
constrained_by: [A-CORE-1, M-LNK-1]
design: [DLG-SETUP-04.E1, DLG-SETUP-04.E2, DLG-SETUP-04.E4, DLG-SETUP-04.S1, DLG-SETUP-04.S3]
requires: [R-SYN-001, R-CPY-002]
hash: 151f547e65cc
---

C1: While a "same" link has no completed first match, A-CORE-1 MUST NOT plan any removal.
C2: A-CORE-1 MUST count files with equal contents as the same, whatever their times, and MUST record them without copying.
C3: A-CORE-1 MUST count files with equal path and size and times within 2 seconds as the same without reading them, and MUST read contents only when path and size are equal but the times are not.
C4: A-UI-1 MUST show the number of equal files, of files on either side only and of files that differ, before anything is copied.
C5: A-CORE-1 MUST apply one choice to all files that differ: the newer, the first side's, the second side's, both, or one by one.
C6: With "the newer", A-CORE-1 MUST leave a file whose times differ by at most 2 seconds as a question.
C7: With "both", A-CORE-1 MUST give the second side's version a name like "Budget (from NAS).xlsx", with the place's own name, and add a number when that name is taken.
C8: With "one by one", A-CORE-1 MUST carry out everything else and open a question for each file that differs.
C9: A-CORE-1 MUST start a first match again when the baseline is lost or its places were chosen anew.
V1: After any first match the number of different file contents, set-aside files included, is not smaller than before.
<!-- file: TC-1.md -->
---
id: TC-1
title: Counting
verifies: [C2, C3, C4]
---

Given 3 equal files with different dates, 2 only on the first side, 1 only on the second and 2 that differ, then the counts are 3, 2, 1 and 2, and only files of equal size with different times were read.
<!-- file: TC-2.md -->
---
id: TC-2
title: Choices
verifies: [C1, C5, C6, C7, C8]
---

For each of the five choices, both sides hold the expected versions, nothing is removed, and replaced versions are set aside.
Given two files that differ and carry the same time, then "the newer" leaves a question.
Given that "Budget (from NAS).xlsx" exists, then "both" makes "Budget (from NAS) 2.xlsx".
<!-- file: TC-3.md -->
---
id: TC-3
title: Lost memory
verifies: [C9]
---

Given a completed link whose baseline is deleted, when a run is due, then a first match is needed and nothing is removed.
<!-- file: prose.md -->
**Requirement.** The first time, BackSync adds and asks but does not remove.

**Rationale.** The user's copies have drifted for years. A file missing on one side may have been deleted on purpose, but nothing records that. A file too many is a nuisance; a file too few may be a loss.

Reading everything over the network could take days on an old NAS, so files that agree in name, size and time are taken as the same.

**Verification.** Core tests with small trees for each choice.
