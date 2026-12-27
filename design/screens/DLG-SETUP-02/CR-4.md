---
id: DLG-SETUP-02.CR-4
target: DLG-SETUP-02
kind: correction
version: 0.3.19
date: 2026-12-27
issue: "#35"
summary: "design audit: corrected to the app as built (#35)"
pins: [definition@0.4.2]
from: f2f8b07c1610
to: 79ab92cfc7a4
---

## Clauses

@ S2 edit
~ state impossible: the folders are one or one is inside the other, a backup would share its destination with another task, tasks would lead in a circle, or the place is a whole drive or share {+with no folder to take instead (E2) +}→ the reason, with the name of the other [-task or a folder to take instead;-]{+task;+} Next is off

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -28,3 +28,8 @@
   .id("E2")
+  VStack(alignment: .leading, spacing: 4) {
+    Pick(label: "Where the backup goes", path: "F:\\Family photos", place: "On Off-site drive")
+    Text("Off-site drive has 40 GB free and 212 GB are needed, so 172 GB are missing. Make room there, or take another place.").bold().frame(width: 672, alignment: .leading)
+  }
   Button("Add another drive").id("E3")
+  Button("Check again").id("E6")
   VStack(alignment: .leading, spacing: 4) { Text("Name of the task").bold(); TextBox("", text: "Family photos").frame(width: 672) }.id("E5")
--- a/prose.md
+++ b/prose.md
@@ -1 +1,3 @@
 The path is what the user types or chooses; the place is shown under it by its name.
+
+The picture shows a second drive that has too little room (S1), so that E6 is there.
```
