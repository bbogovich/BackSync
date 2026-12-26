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
