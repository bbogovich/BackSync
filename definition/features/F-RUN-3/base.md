---
id: F-RUN-3
title: Catch up after being away
status: active
version: 0.2.0
rev: 0
page: FEAT.RUN
slot: features
order: 120
requires: [F-MIR-1, F-BAK-1]
source: [SRC-1]
hash: 3de140eeed1f
---

G1: Coming home after a trip needs no thought.
C1: Work done while the NAS or a drive was away is found and passed on when it is back.
C2: Catching up looks at the files themselves, so nothing is missed because BackSync or the laptop was switched off.
C3: Tasks run in an order that gives the newest files to the backups.
AC1: Files edited on the laptop during a trip reach the NAS and the connected backup drive on return, without the user starting anything (UC-1).
AC2: Files changed on the NAS during the trip reach the laptop in the same catch-up (UC-1).
AC3: A file edited both on the trip and at home is not overwritten; the user is asked (UC-1).
AC4: The user can see that BackSync is catching up, how far it is and when it is done (UC-1).
<!-- file: prose.md -->
**Problem.** Away from home there is no NAS and no backup drive; afterwards nobody remembers what was changed.

**Change.** On return BackSync compares each folder with its memory of the last sync and passes on what is different in both directions.
<!-- file: usecases/UC-1.md -->
---
id: UC-1
title: Come home
---

**Actor:** the user.

**Precondition:** files were edited while away.

**Goal:** have everything in step again.

**Outcome:** laptop, NAS and connected drive agree.
