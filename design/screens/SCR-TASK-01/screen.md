---
id: SCR-TASK-01
title: A task
status: active
version: 0.3.19
rev: 2
maturity: draft
area: TASK
order: 70
kind: screen
serves: [F-RUN-2, F-BAK-2, F-HLT-1, F-CHK-1 (E6)]
satisfies: [F-BAK-2.AC1, F-BAK-2.AC3, F-HLT-1.AC3, F-RUN-2.AC3]
w: 1034
h: 636
hash: 07f9230d2976
pins: [definition@0.4.2]
refs: [DLG-SETUP-02, DLG-TASK-01, SCR-HOME-01]
---

E1: Title and status | the task | name; purpose and when it runs, as "Keep a backup up to date · Automatically"; status (ST-1)
E2: Sides | the task's folders | under "Folder" the first folder with its state; then a table of the other folders, headed "Backup on" or, for two folders that are kept the same, "Other folder", with "State", "Last updated" ("Today, 18:31", a date, or "Never") and "Remind after"; under it what a folder has to say, with its button, as on SCR-HOME-01.E2
E3: Update now | — | runs the task for everything that is connected, also while it is paused; while running it reads "Stop"
E4: Show me first | — | opens DLG-TASK-01; hidden until there is a preview
E5: Skipped files | the last run | a table "Not copied" with file, why and what to do, such as "It is open in another program."; which program is not known; a file that is left out for the same reason at several destinations is listed once
E6: Checkpoints | a checkpoint task | date, files and size; "Open", "Get files back", "Delete…"
E7: Change | — | "Change" opens a form in the page with name, when it runs, the reminder time of each folder and the kept files; "Save" applies them together and "Cancel" leaves them as they are; "Rename" opens the same form at the name; "Add another drive", not for two folders that are kept the same, and "Remove this task…" are buttons of their own
S1: state running: → progress and the file being copied
S2: state nothing skipped: → E5 is hidden
S3: state remove task: → asks in the page, with "Remove the task" and "Keep the task", and says that the files on both sides stay as they are; "Remove the task" stops its run first and returns to SCR-HOME-01
I1: entry: a card on SCR-HOME-01; Back returns there
I2: "Delete…" on a checkpoint names its date and says that it cannot be brought back
A1: E2 is a table with headings, and each row of it and of E5 is read as one sentence
E8: Pause this task | — | holds back what this task does by itself until it is clicked again, "Continue"; separate from SCR-HOME-01.E6
S4: state after a restart: the last run left files out before BackSync was started → instead of E5 a sentence says so, and that "Update now" shows which
S5: state kept files: fewer days, or "Do not keep them", are chosen in E7 → a warning says what is deleted earlier or no longer kept
S6: state add a drive: → the folder is chosen as in DLG-SETUP-02 and refused for the same reasons; nothing is written before "Add", and the page says that an automatic task begins to copy at once
S7: state not saved: a change could not be saved → a sentence says that everything stays as it was
