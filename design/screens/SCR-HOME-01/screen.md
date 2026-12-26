---
id: SCR-HOME-01
title: Home
status: active
version: 0.3.4
rev: 2
maturity: draft
area: HOME
order: 270
kind: screen
serves: [F-HLT-1, F-RUN-1, F-RUN-3, F-SAF-1 (E1 S4)]
satisfies: [F-HLT-1.AC1, F-HLT-1.AC4, F-RUN-3.AC4, F-SAF-1.AC4]
w: 1034
h: 636
hash: ea1ce822478f
pins: [definition@0.4.0]
refs: [DLG-SAFE-01, DLG-SAFE-02, DLG-SETUP-01, SCR-TASK-01]
---

E1: Attention bar | the most serious thing that needs the user | one sentence with what to do; a click opens it; further items are counted, "and 2 more"
E2: Task card | one per task | name, purpose in words, and one line per folder or drive; a click opens SCR-TASK-01
E3: Task status | ST-1 | icon, word and the time of the last complete check; before the first check after a start, "Not checked since BackSync started" and when the task was last up to date
E4: Progress | the running task | files done of files to do, and the time left once it can be estimated
E5: Add a task | — | opens DLG-SETUP-01
E6: Pause everything | — | stops automatic work until it is clicked again, "Continue"; after 24 hours a notification reminds the user
S1: state empty: no task yet → "Nothing is protected yet", the three purposes as large buttons, and a link to the tutorials
S2: state all well: nothing needs the user → no attention bar; the title reads "All your folders are up to date"
S3: state catching up: a place came back → affected cards show "Catching up"
S4: state question: a file or a large change waits → the attention bar opens DLG-SAFE-01 or DLG-SAFE-02
S5: state paused: → a grey bar "Paused. Changes are not being copied."
S6: state memory damaged: what BackSync remembers was damaged and started again → the attention bar says so, that no file was touched, where the damaged data is kept, and that the folders must be compared again; it stays until BackSync is stopped
S7: state memory unusable: a newer BackSync wrote it, or it could not be opened → the attention bar says which, where the data is and what to do; the status is "Problem" and nothing can be started
S8: state away: a folder is away when a task is started by hand → the status is "Away", and a sentence names the folder, says that nothing was copied and asks to connect it or put it back
I1: entry: click on the icon beside the clock, or start BackSync
I2: "Save one now" on a checkpoint card starts a checkpoint at once
A1: each card is announced as one sentence: name, purpose, status
