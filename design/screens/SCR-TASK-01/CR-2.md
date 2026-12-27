---
id: SCR-TASK-01.CR-2
target: SCR-TASK-01
kind: correction
version: 0.3.19
date: 2026-12-27
issue: "#35"
summary: "design audit: corrected to the app as built (#35)"
pins: [definition@0.4.2]
from: b1ee78fb33e0
to: 07f9230d2976
---

## Clauses

@ E1 edit
~ Title and status | the task | [-name,-]{+name;+} purpose and when it runs, {+as "Keep a backup up to date · Automatically"; +}status [-(ST-1); Rename, which opens E7 at the name-]{+(ST-1)+}
@ E2 edit
~ Sides | the task's folders | {+under "Folder" +}the [-original with its state, then each other-]{+first+} folder with its [-state,-]{+state;+} [-last-]{+then+} [-date-]{+a table of the other folders, headed "Backup on" or, for two folders that are kept the same, "Other folder", with "State", "Last updated" ("Today, 18:31", a date, or "Never")+} and [-reminder-]{+"Remind+} [-time;-]{+after";+} under [-them-]{+it+} what a folder has to say, with its button, as on SCR-HOME-01.E2
@ E5 edit
~ Skipped files | the last run | [-name,-]{+a+} [-reason-]{+table+} [-in-]{+"Not+} [-words-]{+copied" with file, why+} and what to do,{+ such as+} "It is open in another [-program";-]{+program.";+} which program is not [-known-]{+known; a file that is left out for the same reason at several destinations is listed once+}
@ E7 edit
~ Change | — |{+ "Change" opens a form in the page with+} name, when it runs, {+the +}reminder time of each [-folder,-]{+folder and the+} kept files; "Save" applies them [-together.-]{+together and "Cancel" leaves them as they are; "Rename" opens the same form at the name;+} "Add another drive", not for two folders that are kept the same, and "Remove this task…" [-have-]{+are+} buttons of their own
@ S3 edit
~ state remove task: → asks in the page,{+ with "Remove the task" and "Keep the task",+} and says that the files on both sides stay as they are; "Remove the task" stops its run first{+ and returns to SCR-HOME-01+}
@ A1 edit
~ E2 is a table with headings, and each row {+of it and of E5 +}is read as one sentence

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -4,15 +4,15 @@
 
-Shell(page: "Home") {
-  HStack(spacing: 10) {
-    Button(icon: "arrow.left").buttonStyle(.subtle)
-    VStack(alignment: .leading, spacing: 2) { Text("Family photos").font(.title2).bold(); Text("Keep a backup up to date · Automatically").foregroundStyle(.secondary) }
-    Spacer()
-    Status(kind: "warn", text: "Up to date except 2 files")
+VStack(alignment: .leading, spacing: 14) {
+  Button("Back")
+  VStack(alignment: .leading, spacing: 4) {
+    Text("Family photos").font(.title2).bold()
+    Text("Keep a backup up to date · Automatically")
+    Status(kind: "warn", text: "Up to date except 2 items · checked at 18:31")
   }
-  .frame(width: 742).id("E1")
+  .id("E1")
   HStack(spacing: 8) {
-    Button("Update now").buttonStyle(.accent).id("E3")
+    Button("Update now").id("E3")
     Button("Show me first").id("E4")
     Button("Pause this task").id("E8")
-    Button("Change", icon: "pencil").id("E7")
+    Button("Change").id("E7")
     Button("Rename")
@@ -22,8 +22,13 @@
   .frame(width: 742)
-  Panel {
-    HStack(spacing: 8) { Image(systemName: "windows.network"); Text("NAS · Family photos").bold(); Text("the original").foregroundStyle(.secondary); Spacer(); Status(kind: "ok", text: "Connected") }
+  VStack(alignment: .leading, spacing: 6) {
+    Text("Folder").font(.headline)
+    Text("\\\\nas\\Family photos")
+    Text("Connected")
+    Text("Backup on").font(.headline)
+    Table(columns: ["Backup on", "State", "Last updated", "Remind after"], rows: [["E:\\Family photos", "Connected", "Today, 18:31", "7 days"], ["F:\\Family photos", "Away since 3 November", "3 November 2026, 20:02", "45 days"]]).frame(width: 742)
   }
-  Table(columns: ["Backup on", "State", "Last updated", "Remind after"], rows: [["Home drive", "Connected", "Today, 18:31", "7 days"], ["Off-site drive", "Away", "3 November 2026", "45 days"]]).frame(width: 742).id("E2")
+  .id("E2")
   Text("Not copied").font(.headline)
-  Table(columns: ["File", "Why", "What to do"], rows: [["2026\\Album.psd", "It is open in another program", "Close it; BackSync tries again by itself"], ["Scans\\Old: list.txt", "Windows does not allow this name", "Rename it on the Mac without the colon"]]).frame(width: 742).id("E5")
+  Table(columns: ["File", "Why", "What to do"], rows: [["2026/Album.psd", "It is open in another program.", "Close it; BackSync tries again by itself."], ["Scans/Old: list.txt", "Windows does not allow “:” in a name.", "Rename it."]]).frame(width: 742).id("E5")
 }
+.padding(24)
--- a/prose.md
+++ b/prose.md
@@ -2,2 +2,2 @@
 
-Not built yet: "Show me first" (E4), the checkpoints (E6, I2). A single drive cannot be taken out of a task.
+Not built yet: "Show me first" (E4, shown in the picture where it will be), the checkpoints (E6, I2). A single drive cannot be taken out of a task; only the whole task can be removed.
```
