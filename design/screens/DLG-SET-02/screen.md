---
id: DLG-SET-02
title: About BackSync
status: active
version: 0.3.28
rev: 0
maturity: draft
area: SET
order: 170
kind: dialog
over: [SCR-SET-01]
serves: [F-HLT-2]
hash: db9f08bcde35
pins: [definition@0.4.3]
---

E1: Version | the app | "Version 0.4.0"
E2: Licences | the app | every part that others made, with its version and the text of its licence, or for the parts of the Windows SDK where its terms are
E3: A report for someone who helps | tasks and last runs | "Show the report" shows the whole text in the dialog; only then "Save the report…" writes it to a file that the user chooses
S1: state report cannot be made or saved: → a sentence says why
I1: entry: "Open" beside "About BackSync" on SCR-SET-01
I2: BackSync sends the report to nobody
A1: the licences and the report are read-only text that can be read and copied with the keyboard
