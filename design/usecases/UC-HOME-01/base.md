---
id: UC-HOME-01
title: See whether all is well
status: active
version: 0.1.0
rev: 0
maturity: draft
area: HOME
order: 120
persona: all
serves: [F-HLT-1, F-RUN-1]
realizes: [F-HLT-1.UC-1, F-RUN-1.UC-1]
satisfies: [F-HLT-1.AC1, F-HLT-1.AC2, F-HLT-1.AC4, F-RUN-1.AC1, F-RUN-1.AC3]
screens: [SCR-HOME-02, SCR-HOME-01, SCR-TASK-01]
hash: 98e4dd5e4adb
pins: [definition@0.2.0]
---

G1: Know in a few seconds whether the files are safe.
P1: At least one task exists.
T1: The user looks at the icon beside the clock, or is notified.
S1: SCR-HOME-02 shows the overall status.
S2: The user clicks it, and SCR-HOME-01 shows every task and what needs attention.
S3: The user opens a task on SCR-TASK-01 to see each side of it.
X1: S2 — a drive is late → the message names it and asks for it to be connected
O1: The user knows that all is well, or what to do next.
<!-- file: prose.md -->
Most days this use case ends at the first step.
