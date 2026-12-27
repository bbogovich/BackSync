---
id: UXR-GEN-004
title: Few notifications
status: active
version: 0.1.0
rev: 0
maturity: draft
area: GEN
order: 60
serves: [F-RUN-1, F-SAF-1, F-SAF-2, F-HLT-1]
satisfies: [F-RUN-1.AC3]
applies_to: [SCR-HOME-02]
hash: f46dbb2c5bef
pins: [definition@0.2.0]
---

C1: BackSync MUST notify only when: a question is waiting, a backup is late or has a problem, a drive has been brought up to date after being away, or a drive can be unplugged.
C2: The same question or late backup MUST NOT be notified more than once a day.
C3: Several questions that arise within one run MUST be combined into one notification.
C4: Clicking a notification MUST open the question or place it is about.
V1: A run with 12 files that have two versions gives one notification.
<!-- file: prose.md -->
An app that talks all day is an app that gets switched off.
