---
id: UC-TASK-01
title: Run a task by hand
status: active
version: 0.1.0
rev: 0
maturity: draft
area: TASK
order: 160
persona: all
serves: [F-RUN-2]
realizes: [F-RUN-2.UC-1]
satisfies: [F-RUN-2.AC1, F-RUN-2.AC2, F-RUN-2.AC3]
screens: [SCR-HOME-01, SCR-TASK-01, DLG-TASK-01]
hash: 6f9af523451d
pins: [definition@0.2.0]
---

G1: A task runs now, and its effect is known beforehand.
P1: The task's places are connected.
T1: The user opens the task on SCR-HOME-01.
S1: On SCR-TASK-01 the user clicks "Show me first".
S2: DLG-TASK-01 lists what would be copied, replaced and removed.
S3: The user clicks "Do this now".
S4: SCR-TASK-01 shows the progress and then the new date.
X1: S2 — there is nothing to do → the dialog says that both sides already agree
X2: S4 — the user clicks "Stop" → the current file is finished and the rest waits for the next run
O1: The task has run once and stays in its chosen mode.
<!-- file: prose.md -->
"Show me first" only looks; it never changes a file.
