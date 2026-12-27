---
id: F-BAK-2
title: Back up to more than one drive
status: active
version: 0.4.2
rev: 2
page: FEAT.BAK
slot: features
order: 70
requires: [F-BAK-1, F-PLC-2]
source: [SRC-1]
hash: 7aa8f0d249f9
refs: [UC-1, UC-2]
---

G1: One folder has several backups, usually with only one drive connected at a time.
C1: One backup task can have several destinations, and each is kept up to date separately.
C2: A drive that has been away gets everything it missed, however long that was.
C3: A drive marked as kept somewhere else has its own, longer reminder time, 45 days unless changed.
AC1: With two drives set up and one connected, that one is brought up to date and the other is shown as away with its last date (UC-1).
AC2: A drive reconnected after two months ends up equal to the original, including deletions (UC-1).
AC3: A second drive can be added to an existing backup without starting the first one again (UC-1).
AC4: An off-site drive is not reported as late before its own reminder time has passed (UC-2).
