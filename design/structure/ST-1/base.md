---
id: ST-1
title: The words for a status
status: active
version: 0.1.0
rev: 0
maturity: draft
order: 20
area: GEN
serves: [F-HLT-1, F-PLC-3]
applies_to: [SCR-HOME-01, SCR-HOME-02, SCR-TASK-01, SCR-PLACE-01]
hash: 0141e10b65da
pins: [definition@0.2.0]
---

S1: "The same" or "Up to date" (green, tick): the last complete check found nothing left to do, and the date is within the reminder time
S2: "Copying" or "Checking" (blue, circling arrows): work is going on
S3: "Away" (grey, moon): the place is not reachable and is not late
S4: "Needs you" (blue, question mark): a question is waiting
S5: "Late" (amber, triangle): the last success is older than the reminder time
S6: "Problem" (red, cross): the last run could not finish, or the last success is older than twice the reminder time
S7: "No backup yet" (amber, triangle): the task has never finished
S8: "Paused" (grey, two bars): the user paused it
S9: "Up to date except 3 files" (amber, triangle): finished, but files were skipped
T1: S1 → S2 — a change is found or a run is started
T2: S2 → S1 — the run finishes and nothing was skipped
T3: S2 → S9 — the run finishes with skipped files
T4: S1 → S3 — the place becomes unreachable
T5: S3 → S5 — the reminder time passes
T6: S5 → S2 — the place is back and a run starts
T7: S2 → S4 — a file or a large change needs an answer
T8: S5 → S6 — twice the reminder time has passed
V1: when several apply, the task shows the first of: S6, S4, S7, S5, S9, S2, S8, S3, S1
<!-- file: prose.md -->
These nine phrases are the only status words in the app. The overall status, on the icon beside the clock and at the top of Home, is the most serious status of any task.
