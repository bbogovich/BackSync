---
id: SCR-TASK-01
title: A task
status: active
version: 0.3.27
rev: 6
maturity: draft
area: TASK
order: 70
kind: screen
serves: [F-RUN-2, F-BAK-2, F-HLT-1, F-CHK-1 (E6)]
satisfies: [F-BAK-2.AC1, F-BAK-2.AC3, F-HLT-1.AC3, F-RUN-2.AC3]
w: 1034
h: 636
hash: 05084f05f171
pins: [definition@0.4.3]
refs: [DLG-SETUP-02, DLG-SETUP-03, DLG-TASK-01, SCR-HOME-01, SCR-REST-01]
---

E1: Title and status | the task | name; purpose and when it runs, as "Keep a backup up to date · Automatically"; status (ST-1)
E2: Sides | the task's folders | under "Folder" the first folder with its state; then a table of the other folders, headed "Backup on", for two folders that are kept the same "Other folder", or for checkpoints "Checkpoints on", with "State", "Last updated" ("Today, 18:31", a date, or "Never") and "Remind after"; under it what a folder has to say, with its button, as on SCR-HOME-01.E2
E3: Update now, or "Save one now" for a checkpoint task | — | runs the task for everything that is connected, also while it is paused; while running it reads "Stop"
E4: Show me first | — | opens DLG-TASK-01, also while the task is paused; a checkpoint task does not have it
E5: Skipped files | the last run | a table "Not copied" with file, why and what to do, such as "It is open in another program."; which program is not known; a file that is left out for the same reason at several destinations is listed once
E6: Checkpoints | the finished checkpoints of a checkpoint task on every place that is connected | a table, the newest first, with date, files, how many were left out, size and place; "Open" shows the folder in File Explorer; "Get files back" opens SCR-REST-01 with this checkpoint chosen; "Delete…"; without any it says "No finished checkpoint is on a place that is connected."
E7: Change | — | "Change" opens a form in the page with name, when it runs, the reminder time of each folder and the kept files; "Save" applies them together and "Cancel" leaves them as they are; "Rename" opens the same form at the name; for a checkpoint task the form has the name and the choices of DLG-SETUP-03.E2, and a new time counts from the last checkpoint at once; "Add another drive", not for two folders that are kept the same, and "Remove this task…" are buttons of their own
S1: state running: → progress and the file being copied
S2: state nothing skipped: → E5 is hidden
S3: state remove task: → asks in the page, with "Remove the task" and "Keep the task", and says that the files on both sides stay as they are; "Remove the task" stops its run first and returns to SCR-HOME-01
I1: entry: a card on SCR-HOME-01; Back returns there
I2: "Delete…" on a checkpoint asks in the page, names its date and place and says that it cannot be brought back, with "Delete the checkpoint" and "Keep the checkpoint"; when the place is away, or other files were in the folder, a sentence says what is still there
A1: E2 is a table with headings, and each row of it, of E5 and of E6 is read as one sentence
E8: Pause this task | — | holds back what this task does by itself until it is clicked again, "Continue"; separate from SCR-HOME-01.E6
S4: state after a restart: the last run left files out before BackSync was started → instead of E5 a sentence says so, and that "Update now" shows which
S5: state kept files: fewer days, or "Do not keep them", are chosen in E7 → a warning says what is deleted earlier or no longer kept
S6: state add a drive: → the folder is chosen as in DLG-SETUP-02 and refused for the same reasons; nothing is written before "Add", and the page says that an automatic task begins to copy at once
S7: state not saved: a change could not be saved → a sentence says that everything stays as it was
