---
id: SCR-REST-01
title: Get files back
status: active
version: 0.3.24
rev: 2
maturity: draft
area: REST
order: 110
kind: screen
serves: [F-RST-1, F-SAF-3 (E6)]
satisfies: [F-RST-1.AC1, F-RST-1.AC2, F-RST-1.AC4, F-SAF-3.AC1]
w: 1034
h: 820
hash: 68437b0db9d3
pins: [definition@0.4.3]
refs: [SCR-HOME-01, SCR-TASK-01]
---

E1: Folder | checkpoint tasks, and "Look on a drive…" for a new computer | which folder to look in, by its path; "Look on a drive…" is a button under the page that asks for a drive or folder, and adds what it finds to this list and chooses it
E2: Checkpoint | the saved checkpoints | date, time and number of files, with the place when there are several; the newest first and chosen; a place that is away is named in a sentence under the choice, because its checkpoints are not known without it
E3: Filter | — | "Deleted", "Changed" and "All files", meaning since the checkpoint, each with its number, and "Deleted" chosen first; under it a search by any part of the name or path, without regard to case
E4: Files | the checkpoint compared with now | a table with file, what happened, then and now, each with date and size; "What happened" is "Deleted", "Changed", "Unchanged", "Still being compared" or "Not known" with the reason; "Open the old version" under it opens the selected file as a copy that can only be read, and the checkpoint stays as it is; "Compare again" compares anew; each row has a tick, also set by the space bar
E5: Put back | the ticked files | "Put back 2 files" to the old place, or "Put them in another folder…"; buttons tick the folder of the selected file, tick all in the list and remove all ticks; a sentence says that the present versions are kept
E6: Recently removed | files set aside by all tasks | the same list for files BackSync replaced or removed, newest first, with place, what happened, date, size and the days left; a search, ticks and "Put back 1 file"; only places that are connected
S1: state no checkpoint: → "No finished checkpoint is on a place that is connected.", what one is for, and "Save one now"; without a checkpoint task the button sets one up
S2: state comparing: → the list fills while comparing, a sentence says how many files are still to read, and old versions can be opened at once
S3: state nothing changed: → "Everything is as it was on 1 December 2026."; when some files could not be compared, it says instead that nothing was found but not everything could be compared
S4: state original away: → no file is called deleted or changed; a sentence says that BackSync does not know, and that old versions can be opened meanwhile; to put files back only "Put them in another folder…"
S5: state kept the same: the folder is kept the same as another → "These files will also appear in the NAS.", before and after putting back
S6: state done: → "2 files are back. The versions they replaced are under Recently removed.", with "Undo"; it stays until the next restore, also after the page was left; files that were not put back are in a table, each with the reason
S7: state not everything known: files could not be compared, or could not be copied when the checkpoint was saved → a sentence gives the number of each; the first are under "All files" with the reason, and never under "Deleted"
S8: state cut off: the drive is to be unplugged or goes away meanwhile, or the list of the checkpoint is missing or damaged → a sentence says which and what to do; what was not compared by then is not known
S9: state putting back: → how many files are done, and "Stop"; what is done stays, and nothing else can be put back meanwhile
S10: state from an unknown drive: → every file is listed as "Not known", a sentence says that there is nothing to compare with and, for a backup, that there is no list to check its files with; only "Put them in another folder…"
S11: state will be asked: so many files were replaced that a task will ask → a sentence names the task, and says that "Put them back" there would undo the restore
I1: entry: "Get files back" on SCR-HOME-01; or "Get files back" on SCR-TASK-01 with the checkpoint chosen
I2: "Tick everything in “Lake”" ticks everything in the folder of the selected file and below it, also what is not listed
A1: the number of ticked files is announced, with how many of them are not in the list now; each row of E4 is read as one sentence
