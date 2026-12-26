---
id: M-LNK-1.CR-1
target: M-LNK-1
kind: revision
version: 0.4.9
date: 2026-12-26
issue: "#9"
summary: "as built (#9): the status is worked out from stored facts and the clock, also during a run and after a restart; a late backup is named and notified"
from: cb2e4e7e4b23
to: e8b54385ab70
---

## Clauses

@ F6 insert after F5
+ created: datetime — counts for the lateness while there is no last success
@ F7 insert after F6
+ lastReminded: datetime · optional — when the user was last told that the link is late

## Files

(none)
