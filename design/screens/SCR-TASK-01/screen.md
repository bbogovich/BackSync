---
id: SCR-TASK-01
title: A task
status: active
version: 0.1.0
rev: 0
maturity: draft
area: TASK
order: 70
kind: screen
serves: [F-RUN-2, F-BAK-2, F-HLT-1, F-CHK-1 (E6)]
satisfies: [F-BAK-2.AC1, F-BAK-2.AC3, F-HLT-1.AC3, F-RUN-2.AC3]
w: 1034
h: 636
hash: 0328a9688838
pins: [definition@0.2.0]
---

E1: Title and status | the task | name, purpose, status (ST-1); Rename
E2: Sides | the task's folders | each folder or drive with its state, last date and reminder time
E3: Update now | — | runs the task for everything that is connected; while running it reads "Stop"
E4: Show me first | — | opens DLG-TASK-01
E5: Skipped files | the last run | name and reason in words, "It is open in Outlook"
E6: Checkpoints | a checkpoint task | date, files and size; "Open", "Get files back", "Delete…"
E7: Change | — | when it runs, reminder time, kept files, "Add another drive", "Remove this task…"
S1: state running: → progress and the file being copied
S2: state nothing skipped: → E5 is hidden
S3: state remove task: → asks, and says that the files on both sides stay as they are
I1: entry: a card on SCR-HOME-01; Back returns there
I2: "Delete…" on a checkpoint names its date and says that it cannot be brought back
A1: E2 is a table with headings
