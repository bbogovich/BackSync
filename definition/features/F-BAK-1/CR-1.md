---
id: F-BAK-1.CR-1
target: F-BAK-1
kind: clarification
version: 0.4.2
date: 2026-12-27
issue: "#35"
summary: "audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added"
from: c4cfbafcd24d
to: c20128055de6
---

## Clauses

@ AC1 edit
~ After an update, the backup holds exactly the files of the original, apart from those BackSync lists as skipped {+and the temporary and system files it always leaves out, such as Thumbs.db and the Mac's ._ files +}(UC-1).
@ AC5 insert after AC4
+ The first run into a folder that already holds files which it would replace or remove says how many and changes nothing there until the user agrees (UC-1).

## Files

(none)
