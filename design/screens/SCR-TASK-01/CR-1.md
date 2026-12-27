---
id: SCR-TASK-01.CR-1
target: SCR-TASK-01
kind: revision
version: 0.3.18
date: 2026-12-26
issue: "#22"
summary: "as built (#22): runs start by themselves, the pause, the page of a task and the switch for the battery"
pins: [definition@0.4.1]
from: 0328a9688838
to: b1ee78fb33e0
---

## Clauses

@ E1 edit
~ Title and status | the task | name, [-purpose,-]{+purpose and when it runs,+} status (ST-1); [-Rename-]{+Rename, which opens E7 at the name+}
@ E2 edit
~ Sides | the task's folders | {+the original with its state, then +}each {+other +}folder[- or drive-] with its state, last date and reminder [-time-]{+time; under them what a folder has to say, with its button, as on SCR-HOME-01.E2+}
@ E3 edit
~ Update now | — | runs the task for everything that is [-connected;-]{+connected, also while it is paused;+} while running it reads "Stop"
@ E4 edit
~ Show me first | — | opens [-DLG-TASK-01-]{+DLG-TASK-01; hidden until there is a preview+}
@ E5 edit
~ Skipped files | the last run | [-name and-]{+name,+} reason in [-words,-]{+words and what to do,+} "It is open in [-Outlook"-]{+another program"; which program is not known+}
@ E7 edit
~ Change | — |{+ name,+} when it runs, reminder [-time,-]{+time of each folder,+} kept [-files,-]{+files; "Save" applies them together.+} "Add another drive", {+not for two folders that are kept the same, and +}"Remove this task…"{+ have buttons of their own+}
@ S3 edit
~ state remove task: → [-asks,-]{+asks in the page,+} and says that the files on both sides stay as they [-are-]{+are; "Remove the task" stops its run first+}
@ A1 edit
~ E2 is a table with [-headings-]{+headings, and each row is read as one sentence+}
@ E8 insert after A1
+ Pause this task | — | holds back what this task does by itself until it is clicked again, "Continue"; separate from SCR-HOME-01.E6
@ S4 insert after E8
+ state after a restart: the last run left files out before BackSync was started → instead of E5 a sentence says so, and that "Update now" shows which
@ S5 insert after S4
+ state kept files: fewer days, or "Do not keep them", are chosen in E7 → a warning says what is deleted earlier or no longer kept
@ S6 insert after S5
+ state add a drive: → the folder is chosen as in DLG-SETUP-02 and refused for the same reasons; nothing is written before "Add", and the page says that an automatic task begins to copy at once
@ S7 insert after S6
+ state not saved: a change could not be saved → a sentence says that everything stays as it was

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -15,4 +15,7 @@
     Button("Show me first").id("E4")
-    Spacer()
+    Button("Pause this task").id("E8")
     Button("Change", icon: "pencil").id("E7")
+    Button("Rename")
+    Button("Add another drive")
+    Button("Remove this task…")
   }
--- a/prose.md
+++ b/prose.md
@@ -1 +1,3 @@
 Everything about one task, including the reasons why a file was not copied.
+
+Not built yet: "Show me first" (E4), the checkpoints (E6, I2). A single drive cannot be taken out of a task.
```
