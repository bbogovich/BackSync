---
id: SCR-TASK-01.CR-5
target: SCR-TASK-01
kind: correction
version: 0.3.23
date: 2026-12-27
issue: "#25"
summary: "as built (#25): \"Get files back\" at each checkpoint opens SCR-REST-01 with it"
pins: [definition@0.4.3]
from: 79d2f7eff0d4
to: 077e77a557ea
---

## Clauses

@ E6 edit
~ Checkpoints | the finished checkpoints of a checkpoint task on every place that is connected | a table, the newest first, with date, files, how many were left out, size and place; "Open" shows the folder in File Explorer; "Get files [-back",-]{+back"+} [-hidden-]{+opens+} [-until-]{+SCR-REST-01+} [-files-]{+with+} [-can-]{+this+} [-be-]{+checkpoint+} [-brought back;-]{+chosen;+} "Delete…"; without any it says "No finished checkpoint is on a place that is connected."

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -34,3 +34,3 @@
     Text("Checkpoints").font(.headline)
-    Table(columns: ["Saved", "Files", "Size", "Checkpoints on", ""], rows: [["1 December 2026, 20:15", "1,204 files", "2 GB", "E:\\", "Open   Delete…"], ["1 November 2026, 20:15", "1,198 files, 2 items left out", "2 GB", "E:\\", "Open   Delete…"]]).frame(width: 742)
+    Table(columns: ["Saved", "Files", "Size", "Checkpoints on", ""], rows: [["1 December 2026, 20:15", "1,204 files", "2 GB", "E:\\", "Open   Get files back   Delete…"], ["1 November 2026, 20:15", "1,198 files, 2 items left out", "2 GB", "E:\\", "Open   Get files back   Delete…"]]).frame(width: 742)
   }
--- a/prose.md
+++ b/prose.md
@@ -2,3 +2,3 @@
 
-Not built yet: "Show me first" (E4, shown in the picture where it will be) and "Get files back" (E6).
+Not built yet: "Show me first" (E4, shown in the picture where it will be).
 The picture shows a backup; the table E6 at its end is there only for a checkpoint task, which has no E5 when nothing was left out. A single drive cannot be taken out of a task; only the whole task can be removed.
```
