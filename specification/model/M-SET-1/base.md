---
id: M-SET-1
title: Settings
status: active
version: 0.4.23
rev: 0
page: ARCH.2
slot: entities
order: 85
level: entity
realizes: [F-RUN-1, F-RUN-2]
reverse_engineered: true
hash: 46b0a06f4b38
---

F1: pausedSince: datetime · optional — since when "Pause everything" holds back automatic runs; empty when it does not
F2: pauseReminded: boolean — whether the user was reminded of this pause
F3: easyOnBattery: boolean — whether large copies wait while the battery is low; true to begin with
I1: There MUST be exactly one record, made with the store
<!-- file: prose.md -->
What holds for all tasks together. A pause of one task is a field of that task (M-TSK-1.F8).
