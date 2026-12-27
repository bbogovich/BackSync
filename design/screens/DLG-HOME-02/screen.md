---
id: DLG-HOME-02
title: Something went wrong
status: active
version: 0.3.14
rev: 0
maturity: draft
area: HOME
order: 16
kind: dialog
over: [SCR-HOME-01]
serves: [F-RUN-1]
w: 554
h: 330
hash: 0435c18f14c7
pins: [definition@0.4.2, design@0.3.19]
---

E1: Title | — | "Something went wrong", with the icon for a problem
E2: Message | — | what happened and what to do: BackSync ran into an unexpected error in its window and goes on running; look at Home to see whether the backups are up to date, and if it happens again, stop BackSync and start it again
E3: Technical details | closed | opens to the kind, the number and the text of the error, and where the log is; the text can be copied
E4: Close this message | — | closes the dialog; Enter and Escape do the same
S1: state has to stop: BackSync cannot go on → E2 says that nothing is copied until it is started again, and E4 is "Stop BackSync"
S2: state one at a time: another error arises while the dialog is open → it goes to the log only, unless BackSync has to stop
I1: entry: an error in BackSync that nothing else explains, also while its window is closed
A1: the focus starts on E4, and the title is a heading
