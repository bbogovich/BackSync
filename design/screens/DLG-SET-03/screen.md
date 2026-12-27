---
id: DLG-SET-03
title: Install or update BackSync
status: active
version: 0.3.29
rev: 0
area: SET
order: 180
kind: dialog
maturity: draft
serves: [F-RUN-1]
satisfies: [F-RUN-1.AC1]
hash: 4e44f0716159
pins: [definition@0.4.3]
---

E1: What happens | the folder that BackSync was started from, and what is installed | title "Install BackSync" or "Update BackSync"; for an installation the version, the folder, that no administrator is needed, and that BackSync starts with Windows from now on; for an update both versions, that tasks, settings and history stay, that a BackSync that is working stops first, and that the old version goes on working if something goes wrong
E2: Install, Update or Install again | — | does it; "Cancel" has the focus at the beginning
S1: state same version: this version is installed already → the title says so, and "Install again" is offered; the installed program itself only says how to update it
S2: state newer version installed: → a sentence says that this one could not read its data; there is only "Close"
S3: state not a whole BackSync: files are missing, or it is the output of a developer's build → a sentence says so and what to do; there is only "Close"
S4: state copying: → a line says so; "Cancel" stops it, and nothing was changed
S5: state changing over: the running BackSync is asked to stop → a line says that it is waited for; this cannot be cancelled
S6: state done: → the title says which version is installed, and a sentence whether it starts with Windows and where to find it
S7: state not done: → a sentence says that nothing was changed or that everything is as before, why, and what to do; the button can be used again
I1: entry: "BackSync.exe --install", started in the folder that was made to be installed
I2: after an installation BackSync opens its window; after an update only its icon is there again, if it was there before
A1: the title and the lines on what goes on are announced when they change
