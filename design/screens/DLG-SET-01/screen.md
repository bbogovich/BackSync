---
id: DLG-SET-01
title: Load settings from a drive
status: active
version: 0.3.28
rev: 0
maturity: draft
area: SET
order: 160
kind: dialog
over: [SCR-SET-01]
serves: [F-RST-1]
satisfies: [F-RST-1.AC4]
hash: c3ae6377de2e
pins: [definition@0.4.3]
---

E1: Copies | the connected drives | "Which settings?": the name of each computer, when its copy was written and the drive it is on; the newest first; the one of this computer is called "This computer"
E2: Tasks | the chosen copy | the names of the tasks that are new here, and of those that are here already and are left as they are
E3: Folders | the chosen copy and this computer | each folder of the new tasks with its address on the other computer, its tasks, and where it was found; "Choose…" shows another one
E4: Names to leave out | the chosen copy | taken over when this computer has no tasks yet; otherwise those that differ are named and nothing is changed
E5: Load | — | stores the tasks, paused; "Look again" looks for copies anew, "Close" changes nothing
S1: state looking: → a sentence that says what is being looked for
S2: state no copy: → "There are no settings on the drives that are connected", and what to do
S3: state unusable copy: a copy is damaged, or a newer BackSync wrote it → a sentence names its drive and the reason; it cannot be chosen
S4: state folder not found: → it can be chosen now or later; the task waits for it; a folder on the network is looked for only after "Load", because Windows may sign in there
S5: state folder refused: a chosen folder cannot be used → the reason beside it, and nothing is loaded
S6: state loaded: → which tasks came in, that they are paused and that their first run asks before it replaces or removes anything; a task that cannot work beside the tasks of this computer is named with the reason
S7: state other computer: → a warning that its tasks must be stopped there first if it is still in use
I1: entry: "Load from a drive…" on SCR-SET-01
I2: loading the same copy again changes no task that has run here; it brings in what is missing, and lets the user show a folder of a task that still waits
A1: every state and every problem is announced when it appears; each "Choose…" is read with the folder it is for
