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
<!-- file: TC-1.md -->
---
id: TC-1
title: Ending after every step
verifies: [C2, C5, C6]
---

For a plan with copies, replacements, removals and folders, end the run after step 1, 2, … n, start again, and compare: the final state is always the same.
<!-- file: TC-2.md -->
---
id: TC-2
title: Changes during a run
verifies: [C1]
---

Given a file that is edited between scan and copy, then it is not touched in this run and is handled in the next.
<!-- file: TC-3.md -->
---
id: TC-3
title: One bad file, and stopping
verifies: [C3, C4]
---

Given 10 files of which the 4th cannot be read, then 9 are copied and one is skipped with its reason.
Given a stop during a 2 GB copy, then the run ends within 2 seconds, and no partial file is left under any name.
<!-- file: prose.md -->
**Requirement.** A run is a series of small steps that are each complete in themselves. It can end anywhere.

**Rationale.** Laptops are closed, drives pulled out and batteries empty.

**Verification.** A test ends the run after every possible step and compares the final states.
