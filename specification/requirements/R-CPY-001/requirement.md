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
