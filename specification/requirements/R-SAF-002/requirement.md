---
id: R-SAF-002
title: Holding a large change
status: active
version: 0.4.24
rev: 3
page: REQ.SAF
slot: reqs
order: 60
source: [F-SAF-2.C1, F-SAF-2.C2, F-SAF-2.AC1, F-SAF-2.AC2, F-SAF-2.AC3]
constrained_by: [A-CORE-1, M-QUE-1, ADR-8]
design: [DLG-SAFE-02.E1, DLG-SAFE-02.E2, DLG-SAFE-02.E3, DLG-SAFE-02.E4, DLG-SAFE-02.E5, DLG-SAFE-02.S1, DLG-SAFE-02.S2]
requires: [R-SYN-003, R-BAK-001]
hash: b0086119cb4f
refs: [A-CORE-1, A-RUN-1, A-UI-1, R-BAK-001]
---

C1: A-CORE-1 MUST hold a run when it would remove or replace, on one side, at least 20 files that are at least 25% of the files in the baseline; the two sides are counted apart, and one side that is held holds the whole run.
C2: A-CORE-1 MUST hold a run that would remove or replace at least one file because the other side holds no file any more; folders that are left there do not count as files.
C3: A-CORE-1 MUST add up removals and replacements over all runs of the last hour for C1, each path once; what a first match (R-BAK-001.C7) or an answer to this question covered is not counted again.
C4: A held run MUST change nothing on either side.
C5: A-UI-1 MUST show the numbers, the folders concerned and the folder in which the change arose.
C6: On "proceed", A-CORE-1 MUST plan again and go ahead when the files that were not in the question, or have changed since, are no more than 10% of those that were, and ask again otherwise; it also asks again when the side has become empty since.
C7: On "putBack", A-CORE-1 MUST copy the removed and replaced files from the other side to where the change arose, setting present versions aside; a file that has changed on either side since the question is left as it is and reported.
C8: While a run is held, A-RUN-1 MUST look every hour whether the change is still there, and withdraw the question when it is not; this look MUST NOT change a file, and a folder that is away leaves the question as it is.
C9: A file that a question named MUST NOT be removed or replaced without an answer until it is back, also when fewer files than in C1 are left, when more than an hour has passed, after a restart of BackSync and after a "putBack" that did not finish; a file that cannot be seen because its folder is skipped goes on waiting.
C10: An answer MUST cover only the destination it was given for. It is used once, for the next run that reaches its end; it is not stored, so after a restart of BackSync the question is asked again.
C11: In a backup, files that only the backup has MUST count as removed for C1, and files that were changed only in the backup MUST NOT count (R-BAK-001.C5).
C12: "putBack" MUST copy only the files of the question. Files that runs of the last hour had already removed or replaced stay in the set-aside files, and A-UI-1 MUST say how many they are.
C13: A "putBack" that is stopped, or cannot put back a file, MUST keep what it has put back, and A-UI-1 MUST name how many files are missing and one of them.
V1: Deleting 500 files one by one within an hour is held after a part of them.
