---
id: SCR-SET-01.CR-1
target: SCR-SET-01
kind: revision
version: 0.3.18
date: 2026-12-26
issue: "#22"
summary: "as built (#22): runs start by themselves, the pause, the page of a task and the switch for the battery"
pins: [definition@0.4.1]
from: f86651a35fcc
to: 173e8bc2c8d5
---

## Clauses

@ E4 edit
~ Go easy on battery | — | on to begin with: when the laptop runs on battery below 20%, [-large-]{+files+} [-copies-]{+larger than 100 MB+} wait{+ until it is plugged in, except in a run that the user started+}
@ I1 replace
- entry: "Settings"; changes apply at once
+ entry: "Settings" on SCR-HOME-01; Back returns there; changes apply at once, and one that cannot be saved is taken back with a sentence that says so

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -1 +1,3 @@
 Few settings, because the choices that matter belong to each task.
+
+Only the switch for the battery (E4) is built. The others come with the settings of the app.
```
