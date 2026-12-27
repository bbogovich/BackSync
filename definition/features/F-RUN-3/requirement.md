---
id: F-RUN-3
title: Catch up after being away
status: active
version: 0.4.2
rev: 1
page: FEAT.RUN
slot: features
order: 120
requires: [F-MIR-1, F-BAK-1]
source: [SRC-1]
hash: 33e46bf57e29
refs: [UC-1]
---

G1: Coming home after a trip needs no thought.
C1: Work done while the NAS or a drive was away is found and passed on when it is back.
C2: Catching up looks at the files themselves, so nothing is missed because BackSync or the laptop was switched off.
C3: Waiting tasks run in this order: keeping folders the same, then backups, then checkpoints, so that a backup receives what was just brought home.
AC1: Files edited on the laptop during a trip reach the NAS and the connected backup drive on return through the tasks that run by themselves, without the user starting anything (UC-1).
AC2: Files changed on the NAS during the trip reach the laptop in the same catch-up (UC-1).
AC3: A file edited both on the trip and at home is not overwritten; the user is asked (UC-1).
AC4: The user can see that BackSync is catching up, how far it is and when it is done (UC-1).
