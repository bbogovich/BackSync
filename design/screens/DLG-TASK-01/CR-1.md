---
id: DLG-TASK-01.CR-1
target: DLG-TASK-01
kind: revision
version: 0.3.27
date: 2026-12-27
issue: "#29"
summary: "as built (#29): what the preview asks first, what it cannot know, when it gives way; not offered for checkpoints"
pins: [definition@0.4.3]
from: c4bab3bba708
to: db9d66641c5d
---

## Clauses

@ E1 replace
- Counts | the comparison | "12 files will be copied · 3 replaced · 1 removed"
+ Counts | the comparison | "12 files will be copied (48 MB) · 3 replaced (2 MB) · 1 removed (4 MB)", then how many are asked about, compared and left as they are; a kind without files is not named; under it the room that the copies need at most; a task with several drives has this for each folder, under its name
@ E2 replace
- List | the comparison | what would happen, file, and where; can be filtered by what would happen
+ List | the comparison | what would happen, file, and where, or why it is left as it is; "Show" filters it by what would happen, with the number of each; it includes the folders that are made or removed and the dates that are corrected
@ E3 edit
~ Do this now | — | runs the task {+as "Update now" does +}and closes the [-dialog-]{+dialog; it answers no question+}
@ S1 replace
- state comparing: → progress and Stop
+ state comparing: → progress and Stop; while something else uses a folder it says that it waits; after Stop it says that not everything is known, and there is no list to run from
@ S2 replace
- state nothing to do: → "Both sides already agree"; E3 is hidden
+ state nothing to do: → "Both sides already agree"; E3 is hidden; when files are left as they are and nothing else would happen, "Nothing would be changed." with the list, and E3 is hidden too
@ S3 edit
~ state changed meanwhile: files changed while the dialog was open → the run follows the new state, and the history shows what was [-done-]{+done; the dialog says before that "Do this now" looks again+}
@ S4 insert after S3
+ state asks first: the run would ask before it changes anything, about the first match or a large change → the question in one sentence, that nothing is changed before the answer, and the files concerned as "Ask about"; nothing is listed as if it would be done
@ S5 insert after S4
+ state not known: new files of the same size on both sides are read only by the run → they are listed as "Compare", and a sentence says that it asks when they are not equal
@ S6 insert after S5
+ state cannot be done: a folder is away, or the drive has too little room → which one, how much is missing, and what to do

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -2,8 +2,13 @@
 import "backsync/shell"
-@Screen(title: "Family photos: what would happen", id: "DLG-TASK-01", device: .desktop, chrome: "windows", window: "dialog")
+@Screen(title: "BackSync", id: "DLG-TASK-01", device: .desktop, chrome: "windows", window: "dialog")
 
 VStack(alignment: .leading, spacing: 14) {
-  Text("Nothing has been changed yet").font(.title2).bold()
-  Text("12 files will be copied · 3 replaced · 1 removed").id("E1")
-  Table(columns: ["What", "File", "Where"], rows: [["Copy", "2026\\Christmas\\IMG_4410.jpg", "to Home drive"], ["Copy", "2026\\Christmas\\IMG_4411.jpg", "to Home drive"], ["Replace", "2026\\Best of.docx", "on Home drive"], ["Remove", "2026\\Blurred.jpg", "from Home drive"]]).frame(width: 672).id("E2")
+  Text("Family photos: what would happen").font(.title2).bold()
+  Text("Nothing has been changed yet").bold()
+  Text("2 files will be copied (8 MB) · 1 replaced (2 MB) · 1 removed (4 MB) · 1 left as they are").id("E1")
+  Text("The copies need at most 10 MB of room in “Home drive”.").foregroundStyle(.secondary)
+  Text("“Do this now” looks at the folders again and goes by what is there then. Files that are in use then are left out.").frame(width: 672, alignment: .leading)
+  Text("Show")
+  ComboBox(items: ["Everything (5)"], selection: "Everything (5)").frame(width: 320)
+  Table(columns: ["What", "File", "Where or why"], rows: [["Copy", "2026\\Christmas\\IMG_4410.jpg", "to “Home drive”"], ["Copy", "2026\\Christmas\\IMG_4411.jpg", "to “Home drive”"], ["Replace", "2026\\Best of.docx", "in “Home drive”"], ["Remove", "2026\\Blurred.jpg", "from “Home drive”"], ["Leave as it is", "2026\\Online.mov", "Its contents are not on this computer."]]).frame(width: 672).id("E2")
   Text("Replaced and removed files can be brought back for 30 days.").foregroundStyle(.secondary)
--- a/prose.md
+++ b/prose.md
@@ -1 +1,3 @@
-Only looks.
+Only looks. It never counts as an answer: what the run has to ask, it asks after "Do this now".
+
+Checkpoints have no such dialog, because a checkpoint only adds a copy.
```
