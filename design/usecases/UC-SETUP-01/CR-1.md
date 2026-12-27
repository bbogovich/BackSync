---
id: UC-SETUP-01.CR-1
target: UC-SETUP-01
kind: correction
version: 0.3.19
date: 2026-12-27
issue: "#35"
summary: "design audit: corrected to the app as built (#35)"
pins: [definition@0.4.2]
from: 8428092f92fa
to: ba5b4401b588
---

## Clauses

@ S3 replace
- On DLG-SETUP-03 the user keeps "Automatically".
+ BackSync compares the two folders and, when both contain files, shows the result on DLG-SETUP-04.
@ S4 replace
- BackSync compares the folders and shows the result on DLG-SETUP-04.
+ The user says what to do with files that differ.
@ S5 replace
- The user says what to do with files that differ.
+ On DLG-SETUP-03 the user keeps "Automatically".
@ X2 edit
~ [-S4-]{+S3+} — one folder is empty → DLG-SETUP-04 is skipped

## Files

(none)
