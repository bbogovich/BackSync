---
id: SCR-TASK-01.CR-3
target: SCR-TASK-01
kind: revision
version: 0.3.21
date: 2026-12-27
issue: "#23"
summary: "as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed"
pins: [definition@0.4.3]
from: 07f9230d2976
to: 177337437944
---

## Clauses

@ E2 edit
~ Sides | the task's folders | under "Folder" the first folder with its state; then a table of the other folders, headed "Backup [-on" or,-]{+on",+} for two folders that are kept the [-same,-]{+same+} "Other folder",{+ or for checkpoints "Checkpoints on",+} with "State", "Last updated" ("Today, 18:31", a date, or "Never") and "Remind after"; under it what a folder has to say, with its button, as on SCR-HOME-01.E2
@ E3 edit
~ Update [-now-]{+now, or "Save one now" for a checkpoint task+} | — | runs the task for everything that is connected, also while it is paused; while running it reads "Stop"
@ E6 replace
- Checkpoints | a checkpoint task | date, files and size; "Open", "Get files back", "Delete…"
+ Checkpoints | the finished checkpoints of a checkpoint task on every place that is connected | a table, the newest first, with date, files, how many were left out, size and place; "Open" shows the folder in File Explorer; "Get files back", hidden until files can be brought back; "Delete…"; without any it says "No finished checkpoint is on a place that is connected."
@ E7 edit
~ Change | — | "Change" opens a form in the page with name, when it runs, the reminder time of each folder and the kept files; "Save" applies them together and "Cancel" leaves them as they are; "Rename" opens the same form at the name; {+for a checkpoint task the form has only the name; +}"Add another drive", not for two folders that are kept the same, and "Remove this task…" are buttons of their own
@ I2 replace
- "Delete…" on a checkpoint names its date and says that it cannot be brought back
+ "Delete…" on a checkpoint asks in the page, names its date and place and says that it cannot be brought back, with "Delete the checkpoint" and "Keep the checkpoint"; when the place is away, or other files were in the folder, a sentence says what is still there
@ A1 edit
~ E2 is a table with headings, and each row of [-it-]{+it, of E5+} and of [-E5-]{+E6+} is read as one sentence

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -32,2 +32,7 @@
   Table(columns: ["File", "Why", "What to do"], rows: [["2026/Album.psd", "It is open in another program.", "Close it; BackSync tries again by itself."], ["Scans/Old: list.txt", "Windows does not allow “:” in a name.", "Rename it."]]).frame(width: 742).id("E5")
+  VStack(alignment: .leading, spacing: 6) {
+    Text("Checkpoints").font(.headline)
+    Table(columns: ["Saved", "Files", "Size", "Checkpoints on", ""], rows: [["1 December 2026, 20:15", "1,204 files", "2 GB", "E:\\", "Open   Delete…"], ["1 November 2026, 20:15", "1,198 files, 2 items left out", "2 GB", "E:\\", "Open   Delete…"]]).frame(width: 742)
+  }
+  .id("E6")
 }
--- a/prose.md
+++ b/prose.md
@@ -2,2 +2,3 @@
 
-Not built yet: "Show me first" (E4, shown in the picture where it will be), the checkpoints (E6, I2). A single drive cannot be taken out of a task; only the whole task can be removed.
+Not built yet: "Show me first" (E4, shown in the picture where it will be) and "Get files back" (E6).
+The picture shows a backup; the table E6 at its end is there only for a checkpoint task, which has no E5 when nothing was left out. A single drive cannot be taken out of a task; only the whole task can be removed.
```
