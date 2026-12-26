---
id: R-CPY-001
title: Copying a file safely
status: active
version: 0.2.0
rev: 0
page: REQ.CPY
slot: reqs
order: 100
source: [F-PLC-3.AC5, F-BAK-1.AC1]
constrained_by: [A-COPY-1]
hash: 232b6956892e
---

C1: A-COPY-1 MUST write a copy to a temporary name ending in `.backsync-part` in the destination folder, and give it the real name only when it is complete.
C2: A-COPY-1 MUST flush the copy to the drive, and compare its size and the SHA-256 of the bytes read with what was written, before it gives the real name.
C3: A-COPY-1 MUST give the copy the original's modified time, and record the time the destination then reports.
C4: A-COPY-1 MUST skip a file that another program has open for writing, with the reason "in use", and MUST try again after 1, 5 and 15 minutes and at each later run.
C5: A-COPY-1 MUST NOT keep the original from being opened or saved by other programs for longer than the reading takes.
C6: A-COPY-1 MUST delete leftover `.backsync-part` files of its own at the start of a run.
C7: A-COPY-1 MUST check the free room before a run and before each file, and keep 1 GB or 1% of the drive free, whichever is less.
V1: At no moment does a file under its real name hold incomplete contents.
<!-- file: TC-1.md -->
---
id: TC-1
title: Failure at any point
verifies: [C1, C2, C6]
---

Given a destination that fails after n bytes, for several n, then the earlier version is still in place under the real name, and after the next run no `.backsync-part` file is left.
<!-- file: TC-2.md -->
---
id: TC-2
title: Times
verifies: [C3]
---

Given a destination that rounds times to 2 seconds, then the baseline holds the rounded time, and the next run plans nothing.
<!-- file: TC-3.md -->
---
id: TC-3
title: Files in use, and room
verifies: [C4, C5, C7]
---

Given a file open for writing, then it is skipped with "in use" and tried again at the stated times.
Given a drive with too little room, then the run does not start and names the missing amount.
<!-- file: prose.md -->
**Requirement.** Write beside, check, then rename. "Compare with what was written" means that the bytes are counted and fingerprinted on their way; reading the drive again is the job of the check in R-HLT-003.

**Rationale.** A rename within a folder either happens or does not. A half-written file under its real name would look like a change next time and spread.

**Verification.** Core tests with a destination that fails after any number of bytes.
