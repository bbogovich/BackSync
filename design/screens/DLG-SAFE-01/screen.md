---
id: DLG-SAFE-01
title: Two versions of a file
status: active
version: 0.3.19
rev: 2
maturity: draft
area: SAFE
order: 120
kind: dialog
over: [SCR-HOME-01]
serves: [F-SAF-1]
satisfies: [F-SAF-1.AC1, F-SAF-1.AC2, F-SAF-1.AC3]
w: 754
h: 426
hash: 45ead284c693
pins: [definition@0.4.2]
refs: [SCR-HOME-01]
---

E1: File | the question | name and folder; when several wait "1 of 3" between "Previous file" and "Next file"
E2: First version | the first place | place, date, size and "Open"; a folder is called "Folder" and has no "Open"
E3: Second version | the second place | the same
E4: Keep this one | — | one button under each version, both alike
E5: Keep both | — | the version from the second place gets a second name, "Budget (from NAS).xlsx"; only there when both are files
E6: Decide later | — | closes the dialog; the question stays on Home
E7: Do the same for all | — | only when other files of the same kind wait between the same two places; applies the next answer to all of them, except those that have changed
E8: Kept versions | the task's kept files | a sentence under the versions says for how many days what is not kept can be brought back
S1: state deleted on one side: → the title is "Budget.xlsx was changed and deleted", that side says "Deleted" and the buttons read "Keep the file" and "Delete it on both sides"
S2: state changed again: a version changed while the dialog was open → its details are refreshed within seconds, with "This version has just changed.", and an answer to the old one is not taken
S3: state one side away: → "“NAS” is away. You can decide now; it is carried out when “NAS” is back.", and it has no "Open"
I1: entry: the notification, or the attention bar on SCR-HOME-01
I2: "Open" shows a read-only copy, so that looking cannot change the file; when it fails, a sentence says so
I3: after an answer the next file is shown; the dialog closes after the last one, also when the questions are withdrawn
I4: closing the window or Esc is "Decide later"
A1: neither version is chosen beforehand, and the focus starts on the file name
