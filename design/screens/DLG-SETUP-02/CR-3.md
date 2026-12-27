---
id: DLG-SETUP-02.CR-3
target: DLG-SETUP-02
kind: revision
version: 0.3.17
date: 2026-12-26
issue: "#20"
summary: "as built (#20): setting up a task in four steps"
pins: [definition@0.4.1]
from: 8e0fec788e02
to: f2f8b07c1610
---

## Clauses

@ E1 edit
~ From | — | "The folder to protect", or "First folder" when two folders are kept the same; {+a box for the path, typed or pasted and taken with Enter or on leaving it, with the place by its name under it; +}"Choose…" offers [-This-]{+"This+} [-laptop,-]{+computer", each+} NAS {+of which a folder is in use +}and{+ the+} connected drives by name, {+each opening the Windows folder picker there, +}and "Type a network [-path…"-]{+path…", which goes to the box,+} for one such as `\\nas\documents`
@ E2 edit
~ To | — | "Where the backup goes", or "Second folder"; {+like E1; +}for a {+whole +}drive, a{+ new+} folder with the task's name is [-suggested-]{+taken, and a sentence says that it is made on "Start"+}
@ E3 edit
~ Add another drive | — | only for a backup; adds one more [-place-]{+place, with "Remove this place"+}
@ E4 edit
~ Room needed | sizes of the folder and the place | "Needs 212 GB · 1.4 TB [-free"-]{+free", under each place+}
@ E6 insert after E5
+ Check again | shown with a refusal | looks at all folders again, after the cause was put right
@ S1 edit
~ state does not fit: → [-"Home-]{+the+} [-drive-]{+reason+} [-has-]{+under+} [-90-]{+the+} [-GB-]{+folder, with the+} free and [-212-]{+the+} [-GB-]{+missing+} [-are needed";-]{+amount;+} Next is off
@ S4 edit
~ state online-only files: OneDrive keeps files online only → "38 files are not on this [-laptop-]{+computer+} and cannot be [-backed up",-]{+copied",+} with how to change [-that-]{+that; Next stays on+}
@ S5 insert after S4
+ state looking: the folders are looked at after each change → "Looking at the folders…"; Next is off until it ends
@ I2 edit
~ a drive that is not known yet {+has the button "Name this drive…", which +}opens [-DLG-PLACE-01-]{+DLG-PLACE-01;+} [-first-]{+Next is off until it has a name+}
@ I3 insert after I2
+ Next, when both folders of a "same" task contain files → compares them here (DLG-SETUP-04.S1), then opens DLG-SETUP-04

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -5,13 +5,14 @@
 struct Pick: View {
-  var icon: String
-  var name: String
-  var hint: String
+  var label: String
+  var path: String
+  var place: String
+  var more: String = ""
   var body: some View {
-    HStack(spacing: 12) {
-      Image(systemName: icon)
-      VStack(alignment: .leading, spacing: 2) { Text(name).bold(); Text(hint).font(.caption).foregroundStyle(.secondary) }
-      Spacer()
-      Button("Choose…")
+    VStack(alignment: .leading, spacing: 4) {
+      Text(label).bold()
+      HStack(spacing: 8) { TextBox("", text: path).frame(width: 570); Button("Choose…") }
+      Text(place)
+      if more != "" { Text(more) }
     }
-    .padding(12).frame(width: 672).background(.cardBg).border(.separator).cornerRadius(6)
+    .frame(width: 672, alignment: .leading)
   }
@@ -20,12 +21,11 @@
 Wizard(step: "Step 2 of 4 · Keep a backup up to date", title: "Which folders?") {
-  Text("The folder to protect").bold()
-  Pick(icon: "windows.network", name: "NAS · Family photos", hint: "Only on the NAS, not on this laptop").id("E1")
-  Text("Where the backup goes").bold()
-  Pick(icon: "local.disk", name: "Home drive · Backups · Family photos", hint: "USB drive, now connected as E:").id("E2")
-  HStack {
-    Button("Add another drive", icon: "plus").id("E3")
-    Spacer()
-    Text("Needs 212 GB · 1.4 TB free").foregroundStyle(.secondary).id("E4")
+  Text("Choose a folder, or type its path, such as \\\\nas\\documents, and press Enter.")
+  Pick(label: "The folder to protect", path: "\\\\nas\\Family photos", place: "On nas").id("E1")
+  VStack(alignment: .leading, spacing: 4) {
+    Pick(label: "Where the backup goes", path: "E:\\Family photos", place: "On Home drive", more: "If this folder is not there yet, BackSync makes it when you click Start.")
+    Text("Needs 212 GB · 1.4 TB free").id("E4")
   }
-  TextBox("Name", text: "Family photos").frame(width: 672).id("E5")
+  .id("E2")
+  Button("Add another drive").id("E3")
+  VStack(alignment: .leading, spacing: 4) { Text("Name of the task").bold(); TextBox("", text: "Family photos").frame(width: 672) }.id("E5")
 }
--- a/prose.md
+++ b/prose.md
@@ -1 +1 @@
-Paths are shown only as a hint under the friendly name.
+The path is what the user types or chooses; the place is shown under it by its name.
```
