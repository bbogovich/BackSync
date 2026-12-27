---
id: SCR-SET-01
title: Settings
status: active
version: 0.3.18
rev: 1
maturity: draft
area: SET
order: 150
kind: screen
serves: [F-RUN-1, F-SAF-3, F-PLC-1 (E3)]
satisfies: [F-RUN-1.AC1, F-SAF-3.AC3]
w: 1034
h: 636
hash: 173e8bc2c8d5
pins: [definition@0.4.1]
refs: [SCR-HOME-01]
---

E1: Start with Windows | — | on to begin with; switching it off says that backups then depend on starting BackSync
E2: Keep removed files for | — | the value suggested for new tasks, 30 days
E3: Files to leave out | — | "Temporary files and files that Windows and Mac make for themselves", on to begin with; and a list of own names such as "*.iso"
E4: Go easy on battery | — | on to begin with: when the laptop runs on battery below 20%, files larger than 100 MB wait until it is plugged in, except in a run that the user started
E5: Save the settings | — | a copy is kept on every backup drive; "Load settings from a drive…" is for a new computer
E6: About | — | version, licences and "Save a report for someone who helps"
S1: state settings loaded: → the tasks are listed and wait until their places are found
I1: entry: "Settings" on SCR-HOME-01; Back returns there; changes apply at once, and one that cannot be saved is taken back with a sentence that says so
A1: every switch has a name and a description
