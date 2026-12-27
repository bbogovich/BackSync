---
id: UXR-GEN-005
title: Say what will happen before it happens
status: active
version: 0.1.0
rev: 0
maturity: draft
area: GEN
order: 70
serves: [F-SET-1, F-RUN-2, F-MIR-2]
satisfies: [F-SET-1.AC3, F-RUN-2.AC2, F-MIR-2.AC2]
applies_to: [DLG-SETUP-04, DLG-SETUP-05, DLG-TASK-01, DLG-SAFE-02]
hash: b3e6f674985c
pins: [definition@0.4.2, design@0.3.19]
---

C1: Before the first run of a task, a summary MUST state in full sentences what will be copied, what happens to deleted files and what will never be done.
C2: An action that removes files MUST state their number and where they can be brought back from.
V1: The summary of each of the three purposes contains a sentence that starts with "BackSync will never".
