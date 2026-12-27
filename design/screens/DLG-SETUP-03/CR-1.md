---
id: DLG-SETUP-03.CR-1
target: DLG-SETUP-03
kind: revision
version: 0.3.17
date: 2026-12-26
issue: "#20"
summary: "as built (#20): setting up a task in four steps"
pins: [definition@0.4.1]
from: f08756abbb4a
to: 80b0a44f73d5
---

## Clauses

@ E1 edit
~ Automatically or Only when I ask | — | "Automatically" copies changes whenever the places are [-connected-]{+connected; until BackSync does that, the choice says that only the first run starts by itself+}
@ E2 edit
~ Repeat | — | only for a [-checkpoint:-]{+checkpoint, hidden until checkpoints can be saved:+} "Only when I ask", "Every week", "Every month", "Every 3 months"
@ E3 edit
~ Remind me | — | per [-drive:-]{+place:+} 7, 14, 30, 45 or 90 days without an update; 7 to start with, 45 when "This drive is kept somewhere else" [-is-]{+was+} ticked{+ in DLG-PLACE-01+}

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -6,4 +6,6 @@
   VStack(alignment: .leading, spacing: 8) {
-    RadioButton("Automatically, whenever the places are connected", checked: true)
+    RadioButton("Automatically", checked: true)
+    Text("Copies changes whenever the places are connected. This version of BackSync makes only the first run by itself. Until a later version does the rest, click Update now on Home after changes.").frame(width: 640, alignment: .leading)
     RadioButton("Only when I ask")
+    Text("Copies changes when you click Update now.")
   }
@@ -11,6 +13,6 @@
   Divider()
-  Text("Remind me when a drive has not been updated for").bold()
+  Text("Remind me when a place has not been updated for").bold()
   VStack(alignment: .leading, spacing: 10) {
-    HStack(spacing: 12) { Image(systemName: "local.disk"); Text("Home drive").frame(width: 140, alignment: .leading); ComboBox(items: ["7 days"], selection: "7 days").frame(width: 120); CheckBox("This drive is kept somewhere else") }
-    HStack(spacing: 12) { Image(systemName: "local.disk"); Text("Off-site drive").frame(width: 140, alignment: .leading); ComboBox(items: ["45 days"], selection: "45 days").frame(width: 120); CheckBox("This drive is kept somewhere else", checked: true) }
+    HStack(spacing: 12) { Text("“Family photos” on Home drive"); Spacer(); ComboBox(items: ["7 days"], selection: "7 days").frame(width: 140) }.frame(width: 672)
+    HStack(spacing: 12) { Text("“Family photos” on Off-site drive"); Spacer(); ComboBox(items: ["45 days"], selection: "45 days").frame(width: 140) }.frame(width: 672)
   }
@@ -18,5 +20,5 @@
   Divider()
-  HStack(spacing: 12) {
+  VStack(alignment: .leading, spacing: 8) {
     Text("Keep removed and replaced files for").bold()
-    ComboBox(items: ["30 days"], selection: "30 days").frame(width: 120)
+    ComboBox(items: ["30 days"], selection: "30 days").frame(width: 200)
   }
```
