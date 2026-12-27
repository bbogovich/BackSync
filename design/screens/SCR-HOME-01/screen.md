---
id: SCR-HOME-01
title: Home
status: active
version: 0.3.29
rev: 19
maturity: draft
area: HOME
order: 270
kind: screen
serves: [F-HLT-1, F-RUN-1, F-RUN-3, F-SAF-1 (E1 S4), F-SAF-2 (S4 S15 S16 I7), F-SAF-3 (S9 I3)]
satisfies: [F-HLT-1.AC1, F-HLT-1.AC4, F-RUN-3.AC4, F-SAF-1.AC4]
w: 1034
h: 636
hash: 1892cab1d3a3
pins: [definition@0.4.3]
refs: [DLG-SAFE-01, DLG-SAFE-02, DLG-SETUP-01, DLG-SETUP-04, F-SAF-2, SCR-HIST-01, SCR-PLACE-01, SCR-REST-01, SCR-SET-01, SCR-TASK-01]
---

E1: Attention bar | everything that waits for the user | under the title, one sentence for each thing, one under the other: what is wrong with BackSync's own data (S6, S7), a change that could not be saved, that Windows looks for BackSync where it is not any more (S19), each large change that waits, the files with two versions, and each late backup (S12); its button, "See what changed…" or else "Choose" (S4), opens the question; it is hidden when there is nothing to say
E2: Task card | one per task | name and purpose in words; the status (E3) with its icon; "Original" and "Backup", or "First folder" and "Second folder", each with its path; a sentence on what happens to changed and deleted files; "Update now", which runs this task alone and is never the default button, and "Show details", which opens SCR-TASK-01 as a click elsewhere on the card does; with several destinations each has its own status in its part, and the sentence and the button of S8 to S11 and S13 to S16 are in the part they concern; a button answers for that destination alone
E3: Task status | ST-1; with several destinations the most serious of theirs, and of equal ones that with the oldest last success | icon and word; for "Up to date" and "Up to date except …" also when the last check ended, "checked at 18:38" or, when that was not today, with the date; for every other status when the task was last up to date, if it ever was; it is the same after a restart
E4: Progress | the running task | files done of files to do, and the time left once it can be estimated; when the status stays more serious than "Copying" during a run (ST-1.V2), they are on a line of their own under it
E5: Add a task | — | opens DLG-SETUP-01
E6: Pause everything | — | starts nothing by itself any more until it is clicked again, "Continue", also over a restart; a run in progress is finished, and what the user starts still runs; after 24 hours one notification reminds the user
S1: state empty: no task yet → "Nothing is protected yet", the three purposes as large buttons, and a link to the tutorials once there are any
S2: state all well: nothing needs the user → no attention bar; the title reads "All your folders are up to date"
S3: state catching up: a place came back → affected cards show "Catching up" during the run that this starts, with the files done of files to do
S4: state question: a file or a large change waits → the attention bar opens DLG-SAFE-01 or DLG-SAFE-02, the large change first; files read "“Budget.xlsx” is not the same in both places. It stays as it is until you choose." or "3 files are not the same in both places. …", with the button "Choose"
S5: state paused: everything is paused → a grey bar "Paused. Changes are not being copied." with the button "Continue"; a task that is paused alone has only its status
S6: state memory damaged: what BackSync remembers was damaged and started again → the attention bar says so, that no file was touched, where the damaged data is kept, and that the folders must be compared again; it stays until BackSync is stopped
S7: state memory unusable: a newer BackSync wrote it, or it could not be opened → the attention bar says which, where the data is and what to do; the status is "Problem" and nothing can be started
S8: state away: a folder is away, seen as soon as it goes or comes back, at the start, every hour, after sleep and when a run is started → the status is "Away" unless a more serious one applies, and a sentence names the folder, says that nothing is copied while it is away and asks to connect it or put it back; for a locked drive, a refused sign-in, a NAS that Windows blocks and a drive that BackSync has let go of to be unplugged the sentence says that instead and what to do
S9: state no room: the drive has too little room for a run → the status is "Problem", and a sentence says that nothing was copied, on which drive and how much more is needed; when the oldest set-aside files would make up for it, it also says how many and how much, and that deleting them cannot be undone
S10: state skipped: files were not copied, replaced or removed → the status counts them, and a sentence names the first and what to do; it gives the exact reason when all are open in another program, or all lack room, and otherwise the possible ones; files that are too large for the drive, and names that Windows does not allow, each have a sentence of their own, with the limit of the drive or what is wrong with the name, and what to change; for open files it says that BackSync tries again by itself while it does
S11: state first match: the backup folder already holds files that differ from the original or that it lacks → the status is "Needs you", and a sentence names the folder, says how many files have to be replaced and how many removed, that nothing has been changed yet, and what the task does with these files: kept for its number of days and where, or not kept; when two folders are kept the same and some files differ, it says that both contain files, with the button "Choose…", which opens the choices of DLG-SETUP-04
S12: state late: the last success, or the making of the task when there was none, is longer ago than the reminder time → the attention bar names the original, the backup and the days, and says what to do, by whether a folder is away or a run is going on; for a repeating checkpoint it says when the last one was saved, and that BackSync saves one by itself once the folder is connected
S13: state after a restart: the last run was skipped, held, stopped or failed before BackSync was started → the status is as before, and a sentence says what is still known and that "Update now" shows the rest
S14: state unsure: BackSync is not certain which drive is connected → the status is "Needs you", and a sentence says that "Update now" asks
S15: state large change: a run is held (F-SAF-2) → the status is "Needs you", and a sentence says how many files are gone or changed and that nothing was changed in the backup; after a restart it says so without the number, until BackSync has looked again
S16: state not put back: "Put them back" could not restore every file → a sentence says how many, names one, and says what to do
I1: entry: click on the icon beside the clock, or start BackSync
I2: "Save one now" on a checkpoint card, in the place of "Update now", starts a checkpoint at once
I3: "Delete 12 files kept there and update", only in S9 with an offer → deletes the files named, then starts the run; nothing is deleted without this click
I4: "Replace or remove 12 files and update", only in S11 → starts the run with this answer; without the click nothing is changed, and "Update now" asks again
I5: "Sign in…", only when the NAS refused the sign-in → opens the Windows sign-in, then starts the run
I6: "Drives and places" → opens SCR-PLACE-01
I8: "Settings" → opens SCR-SET-01 in the same window, with Back at the top
S17: state saves power: large files wait for the charger (SCR-SET-01.E4) → a sentence names one, says that they are copied by themselves once the computer is plugged in, and that "Update now" copies them at once; a checkpoint with such a file is not started at all, and the sentence says so
I7: "See what changed…", in the attention bar and in the line of the destination, only in S15 once the number is known → opens DLG-SAFE-02 for that destination
S18: state checkpoint: the card of a checkpoint task → its destinations are headed "Checkpoints on"; the status says when the last one was saved, "Last checkpoint today, 20:15", with "without 2 items" when it lacks files, or "No checkpoint yet"; without enough room (S9) it offers nothing to delete; when checkpoints are repeated and one failed, was cut off or is missing, the sentence says when BackSync tries again by itself and that "Save one now" does it at once, and a failure that repeats is told beside the clock only the first time
S19: state does not start any more: Windows is to start BackSync from a place where it is not → the attention bar names the place and says what to do: switch "Start with Windows" on again, or install BackSync again; switched off on purpose, nothing is said
I9: "Add a task", "Pause everything" (E5, E6), "Get files back", "History", "Drives and places" and "Settings" → a row of buttons under the cards, in the order Add a task, Get files back, History, Drives and places, Pause everything, Settings; "Get files back" opens SCR-REST-01 and "History" opens SCR-HIST-01, both in the same window, with Back at the top
A1: each card is announced as one sentence: name, purpose, status
