---
id: DLG-HOME-01
title: Stop BackSync?
status: active
version: 0.3.2
rev: 0
maturity: draft
area: HOME
order: 15
kind: dialog
over: [SCR-HOME-02]
serves: [F-RUN-1]
satisfies: [F-RUN-1.AC1]
w: 494
h: 250
pins: [definition@0.4.2, design@0.3.19]
hash: fa8985e7b43d
---

E1: Question | — | "Stop BackSync?"
E2: What it means | — | nothing is copied until BackSync is started again; a file that is being copied now is left out and copied next time
E3: Stop BackSync | — | discards an unfinished copy, ends the app and removes the icon
E4: Keep it running | — | closes the dialog and changes nothing; Escape does the same
S1: state asked again: "Stop BackSync" is chosen while the dialog is open → the open dialog comes to the front
I1: entry: "Stop BackSync" in the menu of SCR-HOME-02
A1: the focus starts on "Keep it running", so that Enter does not stop BackSync by accident
