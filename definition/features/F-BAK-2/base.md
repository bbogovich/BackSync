---
id: F-BAK-2
title: Back up to more than one drive
status: active
version: 0.2.0
rev: 0
page: FEAT.BAK
slot: features
order: 70
requires: [F-BAK-1, F-PLC-2]
source: [SRC-1]
hash: c0bb57f524c7
---

G1: One folder has several backups, usually with only one drive connected at a time.
C1: One backup task can have several destinations, and each is kept up to date separately.
C2: A drive that has been away gets everything it missed, however long that was.
C3: A drive kept somewhere else can have its own, longer reminder time.
AC1: With two drives set up and one connected, that one is brought up to date and the other is shown as away with its last date (UC-1).
AC2: A drive reconnected after two months ends up equal to the original, including deletions (UC-1).
AC3: A second drive can be added to an existing backup without starting the first one again (UC-1).
AC4: An off-site drive is not reported as late before its own reminder time has passed (UC-2).
<!-- file: prose.md -->
**Problem.** One backup beside the computer does not survive a burglary or a fire.

**Change.** The same task feeds a drive that stays at home and one that lives elsewhere. Each has its own memory of where it was, so nobody has to track which drive has what. The off-site one may be a USB drive or a network drive that is brought home now and then.
<!-- file: usecases/UC-1.md -->
---
id: UC-1
title: Alternate between two backup drives
---

**Actor:** the user.

**Precondition:** both drives are set up for the same folder.

**Goal:** two independent backups.

**Outcome:** the connected drive is current and the other's age is known.
<!-- file: usecases/UC-2.md -->
---
id: UC-2
title: Refresh the off-site copy
---

**Actor:** the user.

**Precondition:** the off-site drive was brought home or is reachable on the network.

**Goal:** bring it up to date and take it away again.

**Outcome:** the off-site copy is current and its next reminder is set.
