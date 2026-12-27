---
id: R-CPY-001
title: Copying a file safely
status: active
version: 0.4.26
rev: 2
page: REQ.CPY
slot: reqs
order: 100
source: [F-PLC-3.AC5, F-BAK-1.AC1]
constrained_by: [A-COPY-1]
hash: 1af22a53d158
refs: [A-COPY-1, R-CHK-001]
---

C1: A-COPY-1 MUST write a copy to a temporary name ending in `.backsync-part` in the destination folder, and give it the real name only when it is complete.
C2: A-COPY-1 MUST flush the copy to the drive, and compare its size and the SHA-256 of the bytes read with what was written, before it gives the real name.
C3: A-COPY-1 MUST give the copy the original's modified time, and record the time the destination then reports.
C4: A-COPY-1 MUST skip a file that another program has open for writing, with the reason "in use", and MUST try again 1, 5 and 15 minutes after the end of the run that found it, and at each later run; not for a checkpoint, where another run is another full copy (R-CHK-001.C7).
C5: A-COPY-1 MUST NOT keep the original from being opened or saved by other programs for longer than the reading takes.
C6: A-COPY-1 MUST delete leftover `.backsync-part` files in the destination, and none in an original, at the start of a run.
C7: A-COPY-1 MUST check the free room before a run and before each file, and keep 1 GB or 1% of the drive free, whichever is less.
C8: A run whose plan needs more room at any moment than C7 allows MUST NOT copy anything, and MUST name the missing amount.
C9: A file for which the room no longer suffices during a run MUST be skipped, with the reason "no room".
V1: At no moment does a file under its real name hold incomplete contents.
