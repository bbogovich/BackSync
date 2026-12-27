---
id: SCR-TASK-01.CR-6
target: SCR-TASK-01
kind: revision
version: 0.3.27
date: 2026-12-27
issue: "#29"
summary: "as built (#29): what the preview asks first, what it cannot know, when it gives way; not offered for checkpoints"
pins: [definition@0.4.3]
from: 077e77a557ea
to: 05084f05f171
---

## Clauses

@ E4 edit
~ Show me first | — | opens [-DLG-TASK-01;-]{+DLG-TASK-01,+} [-hidden-]{+also+} [-until-]{+while+} [-there-]{+the task+} is {+paused; +}a [-preview-]{+checkpoint task does not have it+}

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -2,3 +2,2 @@
 
-Not built yet: "Show me first" (E4, shown in the picture where it will be).
 The picture shows a backup; the table E6 at its end is there only for a checkpoint task, which has no E5 when nothing was left out. A single drive cannot be taken out of a task; only the whole task can be removed.
```
