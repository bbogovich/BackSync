---
id: DLG-SAFE-01.CR-1
target: DLG-SAFE-01
kind: revision
version: 0.3.16
date: 2026-12-26
issue: "#19"
summary: "as built (#19): questions about files are stored, shown and answered, and an answer counts only for the versions shown"
pins: [definition@0.4.1]
from: 8e4f2515c65e
to: e296c96292a2
---

## Clauses

@ E1 edit
~ File | the question | name and folder; {+when several wait +}"1 of 3" [-with-]{+between+} [-arrows-]{+"Previous+} [-when-]{+file"+} [-several-]{+and+} [-wait-]{+"Next file"+}
@ E2 edit
~ First version | the first place | place, date, size and {+"Open"; a folder is called "Folder" and has no +}"Open"
@ E4 edit
~ Keep this one | — | one button under each [-version-]{+version, both alike+}
@ E5 edit
~ Keep both | — | the version from the second place gets a second name, "Budget (from [-NAS).xlsx"-]{+NAS).xlsx"; only there when both are files+}
@ E7 edit
~ Do the same for all | — | only when [-several-]{+other+} files [-wait;-]{+of the same kind wait between the same two places;+} applies the next answer to all of [-them-]{+them, except those that have changed+}
@ S1 edit
~ state deleted on one side: →{+ the title is "Budget.xlsx was changed and deleted",+} that side says "Deleted" and the buttons read "Keep the file" and "Delete it on both sides"
@ S2 edit
~ state changed again: a version changed while the dialog was open → its details are [-refreshed,-]{+refreshed within seconds,+} with "This version has just [-changed"-]{+changed.", and an answer to the old one is not taken+}
@ S3 edit
~ state one side away: → [-"The NAS-]{+"“NAS”+} is away. You can decide now; it is carried out when [-the NAS-]{+“NAS”+} is [-back."-]{+back.", and it has no "Open"+}
@ I2 edit
~ "Open" shows a{+ read-only+} copy, so that looking cannot change the [-file-]{+file; when it fails, a sentence says so+}
@ I3 insert after I2
+ after an answer the next file is shown; the dialog closes after the last one, also when the questions are withdrawn
@ I4 insert after I3
+ closing the window or Esc is "Decide later"

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -13,5 +13,5 @@
       HStack(spacing: 8) { Image(systemName: icon); Text(place).font(.headline) }
-      LabeledContent("Changed", value: date)
-      LabeledContent("Size", value: size)
-      HStack { Button("Open"); Spacer(); Button("Keep this one").buttonStyle(.accent) }
+      Text("Changed " + date)
+      Text("Size " + size)
+      HStack { Button("Keep this one"); Button("Open"); Spacer() }
     }
@@ -22,10 +22,12 @@
 VStack(alignment: .leading, spacing: 14) {
-  HStack { Text("Budget.xlsx has two versions").font(.title2).bold(); Spacer(); Text("1 of 3").foregroundStyle(.secondary) }.frame(width: 672).id("E1")
-  Text("It was changed on the laptop and on the NAS since they were last the same. Which one is right?")
+  HStack { Text("Budget.xlsx has two versions").font(.title2).bold(); Spacer() }.frame(width: 672).id("E1")
+  Text("Plans").foregroundStyle(.secondary)
+  HStack(spacing: 8) { Button("Previous file"); Text("1 of 3"); Button("Next file"); Spacer() }.frame(width: 672)
+  Text("It is not the same in “Laptop” and in “NAS”. Which one is right?")
   HStack(spacing: 20) {
-    Version(icon: "this.pc", place: "Laptop · Documents", date: "Today, 08:12", size: "48 KB", tag: "a").id("E2")
-    Version(icon: "windows.network", place: "NAS · Documents", date: "Yesterday, 21:40", size: "51 KB", tag: "b").id("E3")
+    Version(icon: "this.pc", place: "Laptop", date: "12/26/2026 8:12 AM", size: "48 KB", tag: "a").id("E2")
+    Version(icon: "windows.network", place: "NAS", date: "12/25/2026 9:40 PM", size: "51 KB", tag: "b").id("E3")
   }
   .id("E4")
-  Text("The version you do not keep can be brought back for 30 days.").foregroundStyle(.secondary)
+  Text("What you do not keep can be brought back for 30 days.")
   HStack(spacing: 8) { CheckBox("Do the same for the other 2 files").id("E7"); Spacer(); Button("Decide later").id("E6"); Button("Keep both").id("E5") }.frame(width: 672)
--- a/prose.md
+++ b/prose.md
@@ -1 +1,4 @@
 No version is recommended. The dates are there to help, but a clock can be wrong.
+
+The notification opens the dialog at its own file, if that is still waiting. The dialog looks at the files again every few
+seconds while it is open.
```
