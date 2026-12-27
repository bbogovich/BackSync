---
id: ST-1
title: The words for a status
status: active
version: 0.3.19
rev: 3
maturity: draft
order: 20
area: GEN
serves: [F-HLT-1, F-PLC-3]
applies_to: [SCR-HOME-01, SCR-HOME-02, SCR-TASK-01, SCR-PLACE-01]
hash: e99096eda546
pins: [definition@0.4.2]
---

S1: "Up to date" (green, tick): the last complete check found nothing left to do, and the date is within the reminder time
S2: "Copying", "Checking" or, when a place has just come back, "Catching up" (blue, circling arrows): work is going on
S3: "Away" (grey, moon): the place is not reachable and is not late
S4: "Needs you" (blue, question mark): a question is waiting
S5: "Late" (amber, triangle): the last success is older than the reminder time
S6: "Problem" (red, cross): the last run could not finish or was stopped, the last success is older than twice the reminder time, or the status cannot be worked out
S7: "No backup yet", or "Not updated yet" for two folders that are kept the same (amber, triangle): no run of the task has ever finished; one that finished with skipped files counts as finished
S8: "Paused" (grey, two bars): the user paused this task or everything; one that has never finished stays S7
S9: "Up to date except 3 items" (amber, triangle): finished, but files or folders were skipped
T1: S1 → S2 — a change is found or a run is started
T2: S2 → S1 — the run finishes and nothing was skipped
T3: S2 → S9 — the run finishes with skipped files
T4: S1 → S3 — the place becomes unreachable
T5: S3 → S5 — the reminder time passes
T6: S5 → S1 — the place is back and a run has finished with nothing skipped; while it is going on the task stays late (V2)
T7: S2 → S4 — a file or a large change needs an answer
T8: S5 → S6 — twice the reminder time has passed
V1: when several apply, the task shows the first of: S6, S4, S7, S5, S9, S2, S8, S3, S1
T9: S7 → S1 — the first run finishes and nothing was skipped
T10: S2 → S6 — the run cannot finish, or is stopped
V2: the order of V1 also holds while a run is going on, so that a run that hangs cannot hide that the task is late; the progress is then shown beside the status. Only S4 gives way to a run, because the run asks again
V3: the status is worked out from what is stored and the clock, so it is the same after a restart
