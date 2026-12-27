---
id: SCR-REST-01.CR-1
target: SCR-REST-01
kind: correction
version: 0.3.23
date: 2026-12-27
issue: "#25"
summary: "as built (#25): the page shows what was deleted, changed or not known since a checkpoint and opens old versions; what brings files back is not there yet; mockup redrawn without the navigation pane"
pins: [definition@0.4.3]
from: 0d9484d84e77
to: 095946a2610c
---

## Clauses

@ E1 edit
~ Folder | checkpoint tasks, and "Look on a drive…" for a new computer | which folder to look [-in-]{+in, by its path; "Look on a drive…" is hidden until files can be brought back+}
@ E2 edit
~ Checkpoint | the saved checkpoints | date, {+time and +}number of [-files;-]{+files,+} [-those-]{+with+} [-on-]{+the+} [-drives-]{+place when there are several; the newest first and chosen; a place+} that [-are-]{+is+} away [-are-]{+is+} [-grey-]{+named+} [-and-]{+in+} [-name-]{+a sentence under+} the [-drive-]{+choice, because its checkpoints are not known without it+}
@ E3 edit
~ Filter | — | "Deleted", "Changed" and "All files", meaning since the checkpoint, each with its [-number;-]{+number,+} and{+ "Deleted" chosen first; under it+} a search by {+any part of the +}name{+ or path, without regard to case+}
@ E4 replace
- Files | the checkpoint compared with now | tick, name, what happened, then and now; "Open" shows the old version without changing anything
+ Files | the checkpoint compared with now | a table with file, what happened, then and now, each with date and size; "What happened" is "Deleted", "Changed", "Unchanged", "Still being compared" or "Not known" with the reason; "Open the old version" under it opens the selected file as a copy that can only be read, and the checkpoint stays as it is; "Compare again" compares anew; a tick for each file is hidden until files can be brought back
@ E5 edit
~ Put back | the ticked files | "Put back 2 files" to the old place, or "Put them in another [-folder…"-]{+folder…"; hidden until files can be brought back+}
@ E6 edit
~ Recently removed | files set aside by all tasks | the same list for files BackSync replaced or removed, newest first, with the days [-left-]{+left; hidden until files can be brought back+}
@ S1 edit
~ state no checkpoint: → "No {+finished +}checkpoint [-yet",-]{+is on a place that is connected.",+} what one is for, and "Save one [-now"-]{+now"; without a checkpoint task the button sets one up+}
@ S2 edit
~ state comparing: → the list fills while [-comparing;-]{+comparing,+} [-ticking-]{+a+} [-is-]{+sentence+} [-possible-]{+says how many files are still to read, and old versions can be opened+} at once
@ S3 edit
~ state nothing changed: → "Everything is as it was on 1 [-December"-]{+December 2026."; when some files could not be compared, it says instead that nothing was found but not everything could be compared+}
@ S4 replace
- state original away: → only "Put them in another folder…"
+ state original away: → no file is called deleted or changed; a sentence says that BackSync does not know, and that old versions can be opened meanwhile; to put files back only "Put them in another folder…"
@ S7 insert after S6
+ state not everything known: files could not be compared, or could not be copied when the checkpoint was saved → a sentence gives the number of each; the first are under "All files" with the reason, and never under "Deleted"
@ S8 insert after S7
+ state cut off: the drive is to be unplugged or goes away meanwhile, or the list of the checkpoint is missing or damaged → a sentence says which and what to do; what was not compared by then is not known
@ I1 edit
~ entry: "Get files [-back";-]{+back" on SCR-HOME-01;+} or "Get files back" on SCR-TASK-01 with the checkpoint chosen
@ A1 edit
~ the number of ticked files is [-announced-]{+announced; each row of E4 is read as one sentence+}

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -4,19 +4,25 @@
 
-Shell(page: "Files") {
+VStack(alignment: .leading, spacing: 14) {
+  Button("Back")
   Text("Get files back").font(.title2).bold()
+  Text("See which files were deleted or changed since a checkpoint, and open their old versions.").frame(width: 742, alignment: .leading)
   Tabs(["From a checkpoint", "Recently removed"], selection: "From a checkpoint").id("E6")
   HStack(spacing: 16) {
-    ComboBox("Folder", items: ["Family photos"], selection: "Family photos").frame(width: 280).id("E1")
-    ComboBox("As it was on", items: ["1 December 2026, 20:15"], selection: "1 December 2026, 20:15").frame(width: 300).id("E2")
+    ComboBox("Folder", items: ["C:\\Users\\Anna\\Family photos"], selection: "C:\\Users\\Anna\\Family photos").frame(width: 320).id("E1")
+    ComboBox("As it was on", items: ["1 December 2026, 20:15 · 1,204 files"], selection: "1 December 2026, 20:15 · 1,204 files").frame(width: 360).id("E2")
   }
-  HStack(spacing: 10) {
-    Segmented(["Deleted (6)", "Changed (3)", "All files"], selection: "Deleted (6)").frame(width: 330)
-    Spacer()
-    AutoSuggestBox("Search by name").frame(width: 190)
+  Text("Deleted: 6. Changed: 3. Compared with 1 December 2026.")
+  Text("2 files could not be compared, so they may be deleted, changed or as they were. “All files” tells why.").frame(width: 742, alignment: .leading)
+  VStack(alignment: .leading, spacing: 8) {
+    Segmented(["Deleted (6)", "Changed (3)", "All files (1,204)"], selection: "Deleted (6)").frame(width: 400)
+    AutoSuggestBox("Search by name").frame(width: 320)
   }
-  .frame(width: 742).id("E3")
-  Table(columns: ["", "File", "What happened", "Then", "Now"], rows: [["☑", "2026\\Lake\\IMG_2207.jpg", "Deleted", "14 Aug 2026 · 4.1 MB", "—"], ["☑", "2026\\Lake\\IMG_2208.jpg", "Deleted", "14 Aug 2026 · 3.9 MB", "—"], ["☐", "2026\\Lake\\IMG_2212.jpg", "Deleted", "14 Aug 2026 · 4.4 MB", "—"], ["☐", "Lists\\Prints to order.docx", "Deleted", "2 Nov 2026 · 28 KB", "—"]]).frame(width: 742).id("E4")
+  .id("E3")
+  Table(columns: ["", "File", "What happened", "Then", "Now"], rows: [["☑", "2026\\Lake\\IMG_2207.jpg", "Deleted", "14 Aug 2026, 11:02 · 4.1 MB", "—"], ["☑", "2026\\Lake\\IMG_2208.jpg", "Deleted", "14 Aug 2026, 11:03 · 3.9 MB", "—"], ["☐", "2026\\Lake\\IMG_2212.jpg", "Deleted", "14 Aug 2026, 11:09 · 4.4 MB", "—"], ["☐", "Lists\\Prints to order.docx", "Deleted", "2 Nov 2026, 16:40 · 28 KB", "—"]]).frame(width: 742).id("E4")
   HStack(spacing: 8) {
     Button("Open the old version")
-    Spacer()
+    Button("Compare again")
+  }
+  Text("It opens as a copy that you can only read. The checkpoint stays as it is.")
+  HStack(spacing: 8) {
     Button("Put them in another folder…")
@@ -26 +32,2 @@
 }
+.padding(24)
--- a/prose.md
+++ b/prose.md
@@ -1 +1,6 @@
 Deleted files come first, because that is the usual reason to be here.
+
+Not built yet: bringing files back. The ticks in E4, "Look on a drive…" in E1, E5, E6, I2, S4's other folder, S5 and S6 come
+with it. The picture shows the ticks, E5 and E6 where they will be.
+
+A file that BackSync could not look for is never called deleted: it is "Not known", with the reason.
```
