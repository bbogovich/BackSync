---
id: R-SYN-003
title: Carrying out a plan
status: active
version: 0.2.0
rev: 0
page: REQ.SYN
slot: reqs
order: 90
source: [F-MIR-1.C1, F-RUN-2.AC3, F-PLC-3.AC5]
constrained_by: [A-CORE-1, A-STORE-1]
requires: [R-SYN-001, R-CPY-001]
hash: d8ec036bbf5f
---

C1: A-CORE-1 MUST check directly before each action that both files still have the size and time of the scan, and MUST leave the path to the next run otherwise.
C2: A-CORE-1 MUST update the baseline of a path only after the action on it has succeeded, and before the next action on that path.
C3: A-CORE-1 MUST go on with the other files when one fails, and record the reason.
C4: A-CORE-1 MUST stop within 2 seconds between files when asked, and discard an unfinished copy.
C5: After an interruption of any kind, the next run MUST reach the same final state as an uninterrupted run.
C6: A-CORE-1 MUST make folders before the files in them, and remove files before their folders.
V1: A run that is ended by force after each single step, and then repeated, always ends in the same state.
