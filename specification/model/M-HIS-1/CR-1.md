---
id: M-HIS-1.CR-1
target: M-HIS-1
kind: revision
version: 0.4.31
date: 2026-12-27
issue: "#28"
summary: "as built (#28): checking a drive, what counts as damaged, copying again, giving way, the reminder"
from: fd2150775029
to: c00db2b54207
---

## Clauses

@ F2 edit
~ kind: enum — run, putBack, restore, undo, fileAnswer, agreed, matchAnswer, driveAnswer, driveLeft, driveBack, [-placeLeft-]{+placeLeft, placeBack, check+} or [-placeBack-]{+repair+}
@ F7 replace
- copied: integer
+ copied: integer — of a check, the files that were compared
@ F10 replace
- skipped: integer
+ skipped: integer — of a check, the damaged files; of a repair, those that were left
@ F11 replace
- asked: integer
+ asked: integer — of a check, the files that could not be compared

## Files

(none)
