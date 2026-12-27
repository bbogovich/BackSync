---
id: R-SYN-003
title: Carrying out a plan
status: active
version: 0.4.7
rev: 1
page: REQ.SYN
slot: reqs
order: 90
source: [F-MIR-1.C1, F-RUN-2.AC3, F-PLC-3.AC5]
constrained_by: [A-CORE-1, A-STORE-1]
requires: [R-SYN-001, R-CPY-001]
hash: 8b05f3b16a95
refs: [A-CORE-1, R-CPY-001]
pins: [specification@0.4.24]
---

C1: A-CORE-1 MUST check directly before each action that both files still have the size and time of the scan and that neither has become online-only, and MUST leave the path to the next run otherwise.
C2: A-CORE-1 MUST update the baseline of a path only after the action on it has succeeded, and before the next action on that path.
C3: A-CORE-1 MUST go on with the other files when one fails, and record the reason.
C4: A-CORE-1 MUST stop within 2 seconds between files when asked, and discard an unfinished copy.
C5: After an interruption of any kind, the next run MUST reach the same final state as an uninterrupted run.
C6: A-CORE-1 MUST make folders before the files in them, and remove files before their folders.
C7: When a run ended after an earlier version was set aside and before the new one had its name (R-CPY-001.C1), the next run MUST copy the file again and MUST NOT treat it as deleted.
V1: A run that is ended by force after each single step, and then repeated, always ends in the same state.
