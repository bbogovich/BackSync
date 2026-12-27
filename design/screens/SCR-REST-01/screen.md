---
id: SCR-REST-01
title: Get files back
status: active
version: 0.1.0
rev: 0
maturity: draft
area: REST
order: 110
kind: screen
serves: [F-RST-1, F-SAF-3 (E6)]
satisfies: [F-RST-1.AC1, F-RST-1.AC2, F-RST-1.AC4, F-SAF-3.AC1]
w: 1034
h: 636
hash: 0d9484d84e77
pins: [definition@0.4.2, design@0.3.19]
---

E1: Folder | checkpoint tasks, and "Look on a drive…" for a new computer | which folder to look in
E2: Checkpoint | the saved checkpoints | date, number of files; those on drives that are away are grey and name the drive
E3: Filter | — | "Deleted", "Changed" and "All files", meaning since the checkpoint, each with its number; and a search by name
E4: Files | the checkpoint compared with now | tick, name, what happened, then and now; "Open" shows the old version without changing anything
E5: Put back | the ticked files | "Put back 2 files" to the old place, or "Put them in another folder…"
E6: Recently removed | files set aside by all tasks | the same list for files BackSync replaced or removed, newest first, with the days left
S1: state no checkpoint: → "No checkpoint yet", what one is for, and "Save one now"
S2: state comparing: → the list fills while comparing; ticking is possible at once
S3: state nothing changed: → "Everything is as it was on 1 December"
S4: state original away: → only "Put them in another folder…"
S5: state kept the same: the folder is kept the same as another → "These files will also appear on the NAS"
S6: state done: → "2 files are back. The versions they replaced are under Recently removed."
I1: entry: "Get files back"; or "Get files back" on SCR-TASK-01 with the checkpoint chosen
I2: ticking a folder ticks everything in it
A1: the number of ticked files is announced
