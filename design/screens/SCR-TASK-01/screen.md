---
id: SCR-TASK-01
title: A task
status: active
version: 0.3.18
rev: 1
maturity: draft
area: TASK
order: 70
kind: screen
serves: [F-RUN-2, F-BAK-2, F-HLT-1, F-CHK-1 (E6)]
satisfies: [F-BAK-2.AC1, F-BAK-2.AC3, F-HLT-1.AC3, F-RUN-2.AC3]
w: 1034
h: 636
hash: b1ee78fb33e0
pins: [definition@0.4.1]
refs: [DLG-SETUP-02, DLG-TASK-01, SCR-HOME-01]
---

E1: Title and status | the task | name, purpose and when it runs, status (ST-1); Rename, which opens E7 at the name
E2: Sides | the task's folders | the original with its state, then each other folder with its state, last date and reminder time; under them what a folder has to say, with its button, as on SCR-HOME-01.E2
E3: Update now | — | runs the task for everything that is connected, also while it is paused; while running it reads "Stop"
E4: Show me first | — | opens DLG-TASK-01; hidden until there is a preview
E5: Skipped files | the last run | name, reason in words and what to do, "It is open in another program"; which program is not known
E6: Checkpoints | a checkpoint task | date, files and size; "Open", "Get files back", "Delete…"
E7: Change | — | name, when it runs, reminder time of each folder, kept files; "Save" applies them together. "Add another drive", not for two folders that are kept the same, and "Remove this task…" have buttons of their own
S1: state running: → progress and the file being copied
S2: state nothing skipped: → E5 is hidden
S3: state remove task: → asks in the page, and says that the files on both sides stay as they are; "Remove the task" stops its run first
I1: entry: a card on SCR-HOME-01; Back returns there
I2: "Delete…" on a checkpoint names its date and says that it cannot be brought back
A1: E2 is a table with headings, and each row is read as one sentence
E8: Pause this task | — | holds back what this task does by itself until it is clicked again, "Continue"; separate from SCR-HOME-01.E6
S4: state after a restart: the last run left files out before BackSync was started → instead of E5 a sentence says so, and that "Update now" shows which
S5: state kept files: fewer days, or "Do not keep them", are chosen in E7 → a warning says what is deleted earlier or no longer kept
S6: state add a drive: → the folder is chosen as in DLG-SETUP-02 and refused for the same reasons; nothing is written before "Add", and the page says that an automatic task begins to copy at once
S7: state not saved: a change could not be saved → a sentence says that everything stays as it was
