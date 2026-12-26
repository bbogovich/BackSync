---
id: SCR-HOME-01
title: Home
status: active
version: 0.3.6
rev: 4
maturity: draft
area: HOME
order: 270
kind: screen
serves: [F-HLT-1, F-RUN-1, F-RUN-3, F-SAF-1 (E1 S4), F-SAF-3 (S9 I3)]
satisfies: [F-HLT-1.AC1, F-HLT-1.AC4, F-RUN-3.AC4, F-SAF-1.AC4]
w: 1034
h: 636
hash: 22aa25bf79c4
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
S9: state no room: the drive has too little room for a run → the status is "Problem", and a sentence says that nothing was copied, on which drive and how much more is needed; when the oldest set-aside files would make up for it, it also says how many and how much, and that deleting them cannot be undone
S10: state skipped: files were not copied, replaced or removed → the status counts them, and a sentence names the first and what to do; it gives the exact reason when all are open in another program, or all lack room, and otherwise the possible ones; for open files it says that BackSync tries again by itself while it does
S11: state first match: the backup folder already holds files that differ from the original or that it lacks → the status is "Needs you", and a sentence names the folder, says how many files have to be replaced and how many removed, that nothing has been changed yet, and that these files are kept for 30 days and where
I1: entry: click on the icon beside the clock, or start BackSync
I2: "Save one now" on a checkpoint card starts a checkpoint at once
I3: "Delete 12 files kept there and update", only in S9 with an offer → deletes the files named, then starts the run; nothing is deleted without this click
I4: "Replace or remove 12 files and update", only in S11 → starts the run with this answer; without the click nothing is changed, and "Update now" asks again
A1: each card is announced as one sentence: name, purpose, status
