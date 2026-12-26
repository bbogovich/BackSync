---
id: R-CPY-003
title: Names, sizes and formats
status: active
version: 0.2.0
rev: 0
page: REQ.CPY
slot: reqs
order: 120
source: [F-SET-1.AC4, F-HLT-1.AC3, F-CHK-1.AC3]
constrained_by: [A-COPY-1, A-WIN-1]
design: [DLG-SETUP-02.S1, DLG-SETUP-02.S3, SCR-TASK-01.E5]
requires: [R-CPY-001]
hash: d560c5def91a
---

C1: A-COPY-1 MUST skip a file whose name the destination does not allow, with a reason that says what to change.
C2: A-COPY-1 MUST find out at setup whether a destination supports files of 4 GB and hard links, by the format for a drive and by a trial in `.backsync` for a network place.
C3: A-UI-1 MUST name the largest file when the destination cannot hold it, and MUST NOT let the task be created.
C4: A-COPY-1 MUST compare names after bringing them to Unicode form C, and MUST keep the original's spelling when copying.
C5: A file that later grows beyond the destination's limit MUST be skipped with its reason.
V1: A name with an umlaut written by a Mac is not copied again at each run.
<!-- file: TC-1.md -->
---
id: TC-1
title: Names
verifies: [C1, C4]
---

Given "Old: list.txt" and a Windows destination, then it is skipped, and the reason names the colon.
Given "Übung.txt" in both Unicode forms on the two sides, then it is one file and nothing is planned.
<!-- file: TC-2.md -->
---
id: TC-2
title: Limits
verifies: [C2, C3, C5]
---

Given a FAT32 drive and a file of 5 GB, then the task cannot be created and the file is named.
Given a file that grows to 5 GB later, then it is skipped with its reason.
Given a network place where the trial link fails, then hard links are recorded as not supported.
<!-- file: prose.md -->
**Requirement.** What a destination cannot store is said in words, at setup if possible.

**Rationale.** A Mac may write the same letter in two ways, and may allow characters that Windows does not.

**Verification.** Core tests with fake destinations of each format.
