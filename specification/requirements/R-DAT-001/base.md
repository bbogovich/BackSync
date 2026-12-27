---
id: R-DAT-001
title: What is stored, and where
status: active
version: 0.2.0
rev: 0
page: REQ.DAT
slot: reqs
order: 160
source: [F-RUN-3.C2, F-RST-1.AC4, F-PLC-2.C1]
constrained_by: [A-STORE-1, ADR-6]
design: [SCR-SET-01.E5, SCR-SET-01.S1]
requires: [R-PLC-001]
hash: 640b358fb10a
pins: [specification@0.4.24]
---

C1: A-STORE-1 MUST keep its database and logs in the user's local application data folder under `BackSync`.
C2: A-STORE-1 MUST survive a power cut at any moment without losing a completed baseline entry.
C3: A-STORE-1 MUST make a copy of a damaged database, start with an empty one, and tell the user that a first match is needed.
C4: A-STORE-1 MUST write a copy of tasks and places, without file lists or history, to `.backsync-drive` of each backup drive after each change to them.
C5: "Load from a drive" MUST bring in those tasks paused, and ask for each folder that is not found.
C6: Tasks brought in from a drive MUST begin with a first match, and a backup among them MUST NOT remove files before the user has continued it.
C7: BackSync MUST NOT send any data over the internet.
C8: A-STORE-1 MUST carry data over from older versions of its database, and MUST refuse a newer one with a message.
V1: Watching the network during a day of use shows connections to the NAS only.
<!-- file: TC-1.md -->
---
id: TC-1
title: Cut off at any moment
verifies: [C1, C2, C3]
---

Given a process ended at 200 random moments, then every entry reported as done is there after a restart.
Given a damaged file, then a copy is kept and a first match is asked for.
<!-- file: TC-2.md -->
---
id: TC-2
title: Moving to a new computer
verifies: [C4, C5, C6]
---

Given a drive from another computer, then its tasks appear paused; one whose folder is missing asks for it; and a backup with an empty original removes nothing.
<!-- file: TC-3.md -->
---
id: TC-3
title: Older and newer data
verifies: [C8]
---

A database of each earlier version opens with its data; one from a newer version is refused with a message.
<!-- file: TC-M1.md -->
---
id: TC-M1
title: Quiet on the network
verifies: [C7]
---

Record the network connections of the app during a day of use. Only the NAS appears.
<!-- file: prose.md -->
**Requirement.** The memory stays on the laptop; a small copy of the settings travels with each drive.

**Rationale.** When the laptop is lost, the drive alone must be enough to go on. A new, empty laptop must not be mistaken for a folder whose files were deleted, so tasks arrive paused.

**Verification.** Core tests that end the process at random moments.
