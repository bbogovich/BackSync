---
id: R-CHK-002
title: Repeating checkpoints
status: active
version: 0.4.27
rev: 2
page: REQ.CHK
slot: reqs
order: 20
source: [F-CHK-1.C2]
constrained_by: [A-RUN-1]
design: [DLG-SETUP-03.E2, SCR-HOME-01.I2]
requires: [R-CHK-001]
hash: 3a0120a4e412
pins: [specification@0.4.24]
refs: [A-RUN-1, R-RUN-001]
---

C1: A-RUN-1 MUST save a checkpoint when the user asks and its places are present.
C2: For a repeating task, A-RUN-1 MUST save one when a week, a month or three months have passed since the last finished one and both places are present.
C3: A-RUN-1 MUST save one checkpoint, not several, when more than one period has passed.
C4: A-RUN-1 MUST save a checkpoint that is due by itself only after the waiting and running "same" and backup runs that involve its original have ended.
C5: A-RUN-1 MUST count the time from the date that the last finished checkpoint bears, at the same local time of the day, in a shorter month on its last day; a checkpoint that failed MUST be tried again by itself a day later at the earliest, and one that was cut off or stopped an hour later at the earliest.
C6: While copies of more than 100 MB are put off to save power (R-RUN-001.C6), A-RUN-1 MUST put off a checkpoint that is due by itself and holds such a file as a whole, before anything of it is written, and start it when copies are no longer put off.
C7: A changed file MUST NOT start a checkpoint, and a pause of the task or of everything MUST hold back one that is due by itself.
V1: A laptop switched off for three months saves one checkpoint on return.
