---
id: SCR-SET-01.CR-3
target: SCR-SET-01
kind: revision
version: 0.3.28
date: 2026-12-27
issue: "#30"
summary: "as built (#30): files to leave out and what happens when the list changes, the copy of the settings on each backup drive, loading it on a new computer, about and report"
pins: [definition@0.4.3]
from: 583ec4d3f9c6
to: 1113880d2adf
---

## Clauses

@ E2 edit
~ Keep removed{+ and replaced+} files for | — | the value suggested for new tasks, 30 days{+ to begin with; tasks that are there already keep their own; not to keep them warns as in the setup+}
@ E3 replace
- Files to leave out | — | "Temporary files and files that Windows and Mac make for themselves", on to begin with; and a list of own names such as "*.iso"
+ Files to leave out | — | a check box "Leave out temporary and system files", on to begin with; under it the user's own names, such as "*.iso": what is typed is explained in words before "Add", for example "Every file and folder whose name ends with “.iso”"; a name that would leave out nearly everything, that has a folder in it, that no file can have or that is there already is refused with a sentence; each name can be removed; it says that copies which are there already stay and are no longer updated
@ E5 replace
- Save the settings | — | a copy is kept on every backup drive; "Load settings from a drive…" is for a new computer
+ Settings from another computer | — | says that a copy is on every backup drive, that whoever has the drive can read the names of folders and drives in it, and that no files, passwords or history are in it; "Load from a drive…" opens DLG-SET-01
@ E6 edit
~ About{+ BackSync+} | — | {+"Open" shows the +}version,{+ the+} licences and [-"Save a-]{+the+} report for someone who [-helps"-]{+helps (DLG-SET-02)+}
@ S1 edit
~ state settings loaded: → the tasks are listed {+on SCR-HOME-01, paused, +}and wait until their places are [-found-]{+found; the values taken over are shown here+}
@ S2 insert after S1
+ state name removed from E3: → a sentence says that its files are compared with their copies at the next run

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -6,9 +6,19 @@
   Text("Settings").font(.title2).bold()
-  VStack(spacing: 6) {
+  VStack(alignment: .leading, spacing: 6) {
     SettingsCard("Start with Windows", description: "Without this, nothing is copied until you start BackSync") { ToggleSwitch(isOn: true) }.id("E1")
-    SettingsCard("Keep removed and replaced files for", description: "Used for new tasks") { ComboBox(items: ["30 days"], selection: "30 days") }.id("E2")
-    SettingsCard("Leave out temporary and system files", description: "Files that Windows, Office and a Mac make for themselves") { ToggleSwitch(isOn: true) }.id("E3")
+    SettingsCard("Keep removed and replaced files for", description: "Used for new tasks. The tasks you have already keep their own number of days.") { ComboBox(items: ["30 days"], selection: "30 days") }.id("E2")
+    VStack(alignment: .leading, spacing: 8) {
+      Text("Files to leave out").bold()
+      CheckBox("Leave out temporary and system files", checked: true)
+      Text("Files that Windows, Office and a Mac make for themselves, for example Thumbs.db, files that end with .tmp and files that begin with ~$.").foregroundStyle(.secondary).frame(width: 742, alignment: .leading)
+      HStack(spacing: 8) { TextBox("Name to leave out", text: "*.vhdx").frame(width: 640); Button("Add") }
+      Text("Every file and folder whose name ends with “.vhdx”")
+      Text("You can leave out more files and folders by their names, in all tasks. Type a name, or a part of it with * for the rest: *.iso means every file that ends with .iso. It counts in every folder, in capital and small letters alike.").foregroundStyle(.secondary).frame(width: 742, alignment: .leading)
+      Text("Copies that are on your drives already stay there as they are, but are no longer updated. Nothing is deleted because it is left out.").foregroundStyle(.secondary).frame(width: 742, alignment: .leading)
+      HStack(spacing: 8) { Text("*.iso").bold(); Text("Every file and folder whose name ends with “.iso”"); Spacer(); Button("Remove") }.frame(width: 742)
+    }
+    .id("E3")
     SettingsCard("Go easy on battery", description: "While the battery is below 20 %, files larger than 100 MB wait until the computer is plugged in. Files that you update yourself are copied at once.") { CheckBox("Go easy on battery", checked: true) }.id("E4")
-    SettingsCard("Settings from another computer", description: "A copy of the settings is on every backup drive") { Button("Load from a drive…") }.id("E5")
-    SettingsCard("About BackSync", description: "Version, licences, a report for someone who helps") { Button("Open") }.id("E6")
+    SettingsCard("Settings from another computer", description: "A copy of your tasks and settings is on every backup drive that BackSync knows. The names of your folders and drives are in it, so whoever has the drive can read them. No files, no passwords and no history are in it.") { Button("Load from a drive…") }.id("E5")
+    SettingsCard("About BackSync", description: "Version, licences, and a report for someone who helps you") { Button("Open") }.id("E6")
   }
--- a/prose.md
+++ b/prose.md
@@ -2,2 +2,4 @@
 
-Only the check box for the battery (E4) is built: as built the page holds its title, that box and its sentence. The other rows of the picture come with the settings of the app.
+The names in E3 hold for all tasks. A name counts for files and folders in every folder, in capital and small letters alike; it is never a path. Leaving something out never deletes it anywhere.
+
+"Start with Windows" (E1) is not built yet: the page has no row for it so far, and the picture shows where it comes.
```
