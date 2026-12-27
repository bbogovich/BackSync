---
id: R-SAF-001
title: Two versions of a file
status: active
version: 0.4.20
rev: 1
page: REQ.SAF
slot: reqs
order: 50
source: [F-RUN-3.AC3, F-SAF-1.C1, F-SAF-1.C2, F-SAF-1.C3, F-SAF-1.AC1, F-SAF-1.AC2, F-SAF-1.AC3, F-SAF-1.AC4]
constrained_by: [A-CORE-1, M-QUE-1]
design: [DLG-SAFE-01.E2, DLG-SAFE-01.E3, DLG-SAFE-01.E4, DLG-SAFE-01.E5, DLG-SAFE-01.E6, DLG-SAFE-01.E7, DLG-SAFE-01.S1, DLG-SAFE-01.S2, DLG-SAFE-01.S3, UXR-GEN-004]
requires: [R-SYN-001, R-CPY-002]
hash: d77325eec248
refs: [A-CORE-1, A-STORE-1, A-UI-1, R-SYN-002]
pins: [specification@0.4.24]
---

C1: While a question about a file is open, no component MUST change that file on either side.
C2: A-CORE-1 MUST go on with all other files.
C3: A-STORE-1 MUST keep open questions over a restart.
C4: On an answer, A-CORE-1 MUST put the chosen version on both sides and set the other aside; for "both", it MUST name the second side's version as in R-SYN-002.C7 and copy both; for "delete", it MUST set aside the one that is left. What an answer sets aside MUST be kept for at least 30 days.
C5: When a side has changed since the question was shown, A-CORE-1 MUST NOT carry out the answer, and MUST ask again with the new state. This holds for A-UI-1 when it takes the answer, and for A-CORE-1 when it carries it out.
C6: A-CORE-1 MUST keep an answer given while a side is away, and carry it out when both are present, subject to C5.
C7: A-CORE-1 MUST withdraw a question when both sides have become equal.
C8: A-UI-1 MUST NOT mark either version as recommended.
C9: "Both" MUST NOT be offered or carried out when one side holds a folder or nothing at the path.
C10: When a folder that is not kept holds something that was skipped or left out, A-CORE-1 MUST NOT remove it, MUST report the path as skipped, and MUST keep the answer.
V1: No sequence of runs without an answer changes either version.
