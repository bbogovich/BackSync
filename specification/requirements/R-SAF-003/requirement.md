---
id: R-SAF-003
title: Folder pairs that cannot work
status: active
version: 0.4.15
rev: 1
page: REQ.SAF
slot: reqs
order: 70
source: [F-SET-1.AC2]
constrained_by: [A-CORE-1, A-PLACE-1]
design: [DLG-SETUP-02.S2]
requires: [R-PLC-001]
hash: af4f18ba8ea8
refs: [A-PLACE-1]
pins: [specification@0.4.24]
---

C1: A-PLACE-1 MUST refuse a task whose folders are the same or one inside the other, also when they are reached under different addresses.
C2: A-PLACE-1 MUST refuse a folder as a backup's destination when another task writes to it, to a folder in it or to a folder above it.
C3: A-PLACE-1 MUST refuse a "same" task that would connect two folders that other "same" tasks already connect.
C4: A-PLACE-1 MUST allow the destination of one "same" task to be the original of a backup or a checkpoint.
C5: A-PLACE-1 MUST refuse the whole of a drive or network share as a destination, and suggest a folder on it.
C6: A-PLACE-1 MUST refuse any task that would write to a folder a backup writes to, to a folder in it or to a folder above it.
C7: A-PLACE-1 MUST refuse a task when a change could come back through other tasks, of any kind and also through folders inside one another, to the folder where it was made.
C8: A refused folder MUST be left as it was: nothing is written to it, and its drive is not set up.
V1: No accepted set of tasks makes a change travel in a circle.
