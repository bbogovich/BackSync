---
id: R-SYN-002
title: The first match
status: active
version: 0.4.17
rev: 1
page: REQ.SYN
slot: reqs
order: 80
source: [F-MIR-2.C1, F-MIR-2.C2, F-MIR-2.C3, F-MIR-2.AC1, F-MIR-2.AC2, F-MIR-2.AC3, F-MIR-2.AC4]
constrained_by: [A-CORE-1, M-LNK-1]
design: [DLG-SETUP-04.E1, DLG-SETUP-04.E2, DLG-SETUP-04.E4, DLG-SETUP-04.S1, DLG-SETUP-04.S3]
requires: [R-SYN-001, R-CPY-002]
hash: 1b68e763a800
refs: [A-CORE-1, A-UI-1]
pins: [specification@0.4.24]
---

C1: While a "same" link has no completed first match, A-CORE-1 MUST NOT plan any removal.
C2: A-CORE-1 MUST count files with equal contents as the same, whatever their times, and MUST record them without copying.
C3: A-CORE-1 MUST count files with equal path and size and times within 2 seconds as the same without reading them, and MUST read contents only when path and size are equal but the times are not.
C4: A-UI-1 MUST show the number of equal files, of files on either side only and of files that differ, before anything is copied.
C5: A-CORE-1 MUST apply one choice to all files that differ: the newer, the first side's, the second side's, both, or one by one.
C6: With "the newer", A-CORE-1 MUST leave a file whose times differ by at most 2 seconds as a question.
C7: With "both", A-CORE-1 MUST give the second side's version a name like "Budget (from NAS).xlsx", with the place's own name, and add a number when that name is taken; characters that Windows does not allow in a file name become hyphens.
C8: With "one by one", A-CORE-1 MUST carry out everything else and open a question for each file that differs.
C9: A-CORE-1 MUST start a first match again when the baseline is lost or its places were chosen anew.
C10: When both sides hold files, a skipped path counting as one, A-CORE-1 MUST change nothing before there is an answer; when one side holds none, it needs no answer.
C11: A-CORE-1 MUST apply the choice only to the versions that were counted (C4), and MUST leave a differing file that is new or changed since then as a question.
C12: A-CORE-1 MUST count a first match as completed when every step was tried, also when files were skipped or are in question.
C13: When a first match was stopped, was cut off or lacked room, A-CORE-1 MUST start it again without using the baseline it had recorded.
C14: A-CORE-1 MUST leave a path that is a file on one side and a folder on the other as a question, with every choice.
V1: After any first match the number of different file contents, set-aside files included, is not smaller than before.
