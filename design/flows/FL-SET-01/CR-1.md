---
id: FL-SET-01.CR-1
target: FL-SET-01
kind: revision
version: 0.3.28
date: 2026-12-27
issue: "#30"
summary: "as built (#30): files to leave out and what happens when the list changes, the copy of the settings on each backup drive, loading it on a new computer, about and report"
pins: [definition@0.4.3]
from: 4964092fd65d
to: 503daebb8451
---

## Clauses

@ N2 edit
~ action "Load the settings from a backup drive" [-[SCR-SET-01]-]{+[DLG-SET-01]+} → N3

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -1 +1 @@
-Not built yet. The tasks arrive paused.
+The tasks arrive paused, and wait for folders that are not found. After "Continue" the first run compares the folders anew, and asks before it replaces or removes anything on a backup.
```
