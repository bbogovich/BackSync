---
id: R-SAF-003
title: Folder pairs that cannot work
status: active
version: 0.2.0
rev: 0
page: REQ.SAF
slot: reqs
order: 70
source: [F-SET-1.AC2]
constrained_by: [A-CORE-1, A-PLACE-1]
design: [DLG-SETUP-02.S2]
requires: [R-PLC-001]
hash: 2ea22c58eeca
---

C1: A-PLACE-1 MUST refuse a task whose folders are the same or one inside the other, also when they are reached under different addresses.
C2: A-PLACE-1 MUST refuse a folder as a backup's destination when another task writes to it, to a folder in it or to a folder above it.
C3: A-PLACE-1 MUST refuse a "same" task that would connect two folders that other "same" tasks already connect.
C4: A-PLACE-1 MUST allow the destination of one "same" task to be the original of a backup or a checkpoint.
C5: A-PLACE-1 MUST refuse the whole of a drive or network share as a destination, and suggest a folder on it.
V1: No accepted set of tasks makes a change travel in a circle.
<!-- file: TC-1.md -->
---
id: TC-1
title: Arrangements
verifies: [C1, C2, C3, C4, C5]
---

A table of 12 arrangements gives the stated answer and reason, among them: the same folder by letter and by address; a folder in the other; two backups into one folder; A–B, B–C and then C–A; laptop–NAS the same with a backup of the NAS; and the root of a drive.
<!-- file: prose.md -->
**Requirement.** Pairs that would copy into themselves or fight over a folder are refused with a reason.

**Rationale.** The same folder may be known as `N:\Docs` and as `\\nas\docs`; the marker shows that it is one.

**Verification.** Core tests with a table of arrangements.
