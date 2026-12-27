---
id: UXR-GEN-004
title: Few notifications
status: active
version: 0.3.26
rev: 2
maturity: draft
area: GEN
order: 60
serves: [F-RUN-1, F-SAF-1, F-SAF-2, F-HLT-1]
satisfies: [F-RUN-1.AC3]
applies_to: [SCR-HOME-02]
hash: 92a34f5760d4
pins: [definition@0.4.3]
---

C1: BackSync MUST notify only when: a question is waiting, a backup is late or has a problem, a drive has been brought up to date after being away, a drive can be unplugged, everything has been paused for 24 hours, or a drive has not been checked for 6 months.
C2: The same question or late backup MUST NOT be notified more than once a day.
C3: Several questions that arise within one run MUST be combined into one notification.
C4: Clicking a notification MUST open the question or place it is about.
C5: A run that nobody started MUST NOT notify again of what is known: a held change, an open question or a problem is told as C2 says, however often the run is repeated.
V1: A run with 12 files that have two versions gives one notification.
