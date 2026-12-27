---
id: DLG-SETUP-04.CR-1
target: DLG-SETUP-04
kind: revision
version: 0.3.17
date: 2026-12-26
issue: "#20"
summary: "as built (#20): setting up a task in four steps"
pins: [definition@0.4.1]
from: 27e758b645e4
to: 91a0595828e5
---

## Clauses

@ E1 edit
~ Result | the comparison | four lines: already the same, only on the first, only on the second, different; each line opens its list of {+files; a fifth line counts +}files{+ that are left as they are because they cannot be read now+}
@ E2 edit
~ What to do with files that differ | — | "Keep the newer one", "Keep the one on Laptop", "Keep the one on NAS", "Keep both", "Let me decide one by [-one"-]{+one"; none is chosen to start with, and Next is off until one is+}
@ E4 edit
~ Files that differ | the comparison | name and both dates; {+each date is +}a [-double-]{+button+} [-click-]{+that+} opens [-a-]{+that+} version
@ S1 edit
~ state comparing: →{+ on DLG-SETUP-02,+} "Comparing 18,240 files…" with progress and [-Stop-]{+Stop, which stays there+}
@ I1 replace
- entry: after DLG-SETUP-02, when both folders contain files
+ entry: after DLG-SETUP-02, when both folders contain files; or "Choose…" on SCR-HOME-01.S11 for a task whose answer was not used, as after a restart: then in a window of its own with "Go ahead" and "Decide later"

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -5,8 +5,5 @@
 struct Count: View {
-  var number: String
   var text: String
-  var act: String
   var body: some View {
-    HStack(spacing: 12) { Text(number).bold().frame(width: 70, alignment: .trailing); Text(text).frame(width: 260, alignment: .leading); Text(act).foregroundStyle(.secondary); Spacer(); HyperlinkButton("Show") }
-      .frame(width: 672)
+    HStack(spacing: 10) { Image(systemName: "chevron.right"); Text(text); Spacer() }.frame(width: 672)
   }
@@ -15,12 +12,22 @@
 Wizard(step: "Step 3 of 4 · Keep two folders the same", title: "Both folders already contain files") {
-  VStack(alignment: .leading, spacing: 2) {
-    Count(number: "17,902", text: "already the same", act: "nothing to do")
-    Count(number: "214", text: "only on Laptop · Documents", act: "will be copied to the NAS")
-    Count(number: "96", text: "only on NAS · Documents", act: "will be copied to the laptop")
-    Count(number: "28", text: "different", act: "choose below")
+  VStack(alignment: .leading, spacing: 8) {
+    Count(text: "17,902 already the same: nothing to do")
+    Count(text: "214 only on Laptop: will be copied to NAS")
+    Count(text: "96 only on NAS: will be copied to Laptop")
+    Count(text: "28 different: choose below")
   }
   .id("E1")
-  ComboBox("What should happen to the 28 files that differ?", items: ["Let me decide one by one"], selection: "Let me decide one by one").frame(width: 672).id("E2")
   Table(columns: ["File", "Laptop", "NAS"], rows: [["Budget.xlsx", "12 Dec 2026, 09:14", "3 Nov 2026, 20:02"], ["Letters\\Insurance.docx", "8 Jan 2025, 17:30", "19 May 2025, 11:45"], ["Recipes.docx", "2 Feb 2024, 08:10", "2 Feb 2024, 19:26"]]).frame(width: 672).id("E4")
-  InfoBar("Nothing is deleted", message: "Versions that are not kept can be brought back for 30 days.", severity: .informational, isClosable: false).frame(width: 672).id("E3")
+  Text("Click a date to open that version.")
+  VStack(alignment: .leading, spacing: 8) {
+    Text("What should happen to the files that differ?").bold()
+    RadioButton("Keep the newer one")
+    Text("Uses the dates shown; check a few first.")
+    RadioButton("Keep the one on Laptop")
+    RadioButton("Keep the one on NAS")
+    RadioButton("Keep both")
+    RadioButton("Let me decide one by one", checked: true)
+  }
+  .id("E2")
+  Text("Nothing is deleted. Versions that are not kept can be brought back for 30 days.").id("E3")
 }
```
