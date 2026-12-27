---
id: R-CPY-001.CR-2
target: R-CPY-001
kind: revision
version: 0.4.26
date: 2026-12-27
issue: "#23"
summary: "as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed"
from: abc167c6147d
to: 1af22a53d158
---

## Clauses

@ C4 edit
~ A-COPY-1 MUST skip a file that another program has open for writing, with the reason "in use", and MUST try again 1, 5 and 15 minutes after the end of the run that found it, and at each later [-run.-]{+run; not for a checkpoint, where another run is another full copy (R-CHK-001.C7).+}

## Files

(none)
