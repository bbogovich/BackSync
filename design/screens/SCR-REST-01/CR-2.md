---
id: SCR-REST-01.CR-2
target: SCR-REST-01
kind: revision
version: 0.3.24
date: 2026-12-27
issue: "#26"
summary: "as built (#26): damaged files are put nowhere, live backups are checked against the drive, ticks, undo, another computer's drive, and marks for the tasks"
pins: [definition@0.4.3]
from: 095946a2610c
to: 68437b0db9d3
---

## Clauses

@ meta.h
- 636
+ 820
@ E1 edit
~ Folder | checkpoint tasks, and "Look on a drive…" for a new computer | which folder to look in, by its path; "Look on a drive…" is [-hidden-]{+a+} [-until-]{+button+} [-files-]{+under+} [-can-]{+the+} [-be-]{+page+} [-brought-]{+that+} [-back-]{+asks for a drive or folder, and adds what it finds to this list and chooses it+}
@ E4 edit
~ Files | the checkpoint compared with now | a table with file, what happened, then and now, each with date and size; "What happened" is "Deleted", "Changed", "Unchanged", "Still being compared" or "Not known" with the reason; "Open the old version" under it opens the selected file as a copy that can only be read, and the checkpoint stays as it is; "Compare again" compares anew; {+each row has +}a [-tick-]{+tick,+} [-for-]{+also+} [-each-]{+set+} [-file-]{+by+} [-is-]{+the+} [-hidden-]{+space+} [-until files can be brought back-]{+bar+}
@ E5 edit
~ Put back | the ticked files | "Put back 2 files" to the old place, or "Put them in another folder…"; [-hidden-]{+buttons+} [-until-]{+tick+} [-files-]{+the+} [-can-]{+folder+} [-be-]{+of+} [-brought-]{+the+} [-back-]{+selected file, tick all in the list and remove all ticks; a sentence says that the present versions are kept+}
@ E6 edit
~ Recently removed | files set aside by all tasks | the same list for files BackSync replaced or removed, newest first, with {+place, what happened, date, size and +}the days left; [-hidden-]{+a+} [-until-]{+search,+} [-files-]{+ticks+} [-can-]{+and+} [-be brought-]{+"Put+} back{+ 1 file"; only places that are connected+}
@ S5 edit
~ state kept the same: the folder is kept the same as another → "These files will also appear [-on-]{+in+} the [-NAS"-]{+NAS.", before and after putting back+}
@ S6 replace
- state done: → "2 files are back. The versions they replaced are under Recently removed."
+ state done: → "2 files are back. The versions they replaced are under Recently removed.", with "Undo"; it stays until the next restore, also after the page was left; files that were not put back are in a table, each with the reason
@ S9 insert after S8
+ state putting back: → how many files are done, and "Stop"; what is done stays, and nothing else can be put back meanwhile
@ S10 insert after S9
+ state from an unknown drive: → every file is listed as "Not known", a sentence says that there is nothing to compare with and, for a backup, that there is no list to check its files with; only "Put them in another folder…"
@ S11 insert after S10
+ state will be asked: so many files were replaced that a task will ask → a sentence names the task, and says that "Put them back" there would undo the restore
@ I2 replace
- ticking a folder ticks everything in it
+ "Tick everything in “Lake”" ticks everything in the folder of the selected file and below it, also what is not listed
@ A1 edit
~ the number of ticked files is [-announced;-]{+announced, with how many of them are not in the list now;+} each row of E4 is read as one sentence

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -7,3 +7,3 @@
   Text("Get files back").font(.title2).bold()
-  Text("See which files were deleted or changed since a checkpoint, and open their old versions.").frame(width: 742, alignment: .leading)
+  Text("See which files were deleted or changed since a checkpoint, open their old versions, or put them back.").frame(width: 742, alignment: .leading)
   Tabs(["From a checkpoint", "Recently removed"], selection: "From a checkpoint").id("E6")
@@ -26,7 +26,18 @@
   Text("It opens as a copy that you can only read. The checkpoint stays as it is.")
-  HStack(spacing: 8) {
-    Button("Put them in another folder…")
-    Button("Put back 2 files").buttonStyle(.accent)
+  VStack(alignment: .leading, spacing: 8) {
+    HStack(spacing: 8) {
+      Button("Tick everything in “2026\\Lake”")
+      Button("Tick all files in this list")
+      Button("Remove all ticks")
+    }
+    Text("2 files are ticked.")
+    Text("These files will also appear in the NAS.")
+    HStack(spacing: 8) {
+      Button("Put them in another folder…")
+      Button("Put back 2 files").buttonStyle(.accent)
+    }
   }
   .frame(width: 742).id("E5")
+  Button("Look on a drive…")
+  Text("For checkpoints and backups of another computer. BackSync only reads that drive.")
 }
--- a/prose.md
+++ b/prose.md
@@ -2,4 +2,6 @@
 
-Not built yet: bringing files back. The ticks in E4, "Look on a drive…" in E1, E5, E6, I2, S4's other folder, S5 and S6 come
-with it. The picture shows the ticks, E5 and E6 where they will be.
+"Undo" sets the restored files aside again and puts the versions they replaced back. A file that was changed since then stays as
+it is and is named.
+
+A damaged file in a checkpoint is not put back: the present file stays, and the table says so.
 
```
