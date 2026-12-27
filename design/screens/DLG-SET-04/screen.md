---
id: DLG-SET-04
title: Remove BackSync
status: active
version: 0.3.29
rev: 0
area: SET
order: 190
kind: dialog
maturity: draft
serves: [F-RUN-1]
satisfies: [F-RUN-1.AC1]
hash: 3c08f41a3942
pins: [definition@0.4.3]
---

E1: What happens | — | "Remove BackSync?"; no backup runs any more after this; the user's files, the backups, the checkpoints, the files that were set aside and the small files in the backup folders stay; a BackSync that is working stops first
E2: Also delete the settings and history of BackSync | — | a check box, not ticked to begin with; the sentence under it names their folder and says what each choice means for installing BackSync again
E3: Remove | — | does it; "Cancel" has the focus at the beginning
S1: state done: → "BackSync is removed", that no backup runs any more, whether settings and history are still there and where, and that the program's folder disappears after the dialog is closed
S2: state settings and history not all deleted: → a sentence names the folder, which the user can delete
S3: state not done: BackSync did not stop, or Windows did not take the change → a sentence says so and what to do; the button can be used again
I1: entry: "Uninstall" at BackSync in the installed apps of Windows
A1: the title and the lines on what goes on are announced when they change
