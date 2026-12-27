---
id: DLG-PLACE-01.CR-3
target: DLG-PLACE-01
kind: clarification
version: 0.3.19
date: 2026-12-27
issue: "#35"
summary: "design audit: flows, the error dialog, the large-change screens and the copied drive (#35)"
pins: [definition@0.4.2]
from: 9998f143056b
to: 9f6a6822afe0
---

## Clauses

@ I1 edit
~ entry: choosing an unknown drive during [-setup,-]{+setup or with "Add another drive" on SCR-TASK-01,+} "Add a drive" on SCR-PLACE-01, or an unsure match; while the window is closed or minimised a notification says that there is a question, and the dialog opens when it is clicked or when the window is opened

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -6,2 +6,3 @@
   Text("Is this Home drive?").font(.title2).bold()
+  Text("That did not work. BackSync could not write to “Home drive”, or a folder on it already belongs to another backup. Check that the drive isn't write-protected, then try again.").bold().frame(width: 600, alignment: .leading).id("E5")
   Text("It carries Home drive's mark, but its serial number is different. This happens after a drive was copied or formatted.").frame(width: 600, alignment: .leading)
--- a/prose.md
+++ b/prose.md
@@ -1,2 +1,3 @@
-Asked once for each new drive, and again only when something does not add up.
+Asked once for each new drive, and again only when something does not add up. One case is not asked about: a sector-by-sector copy
+of a drive, connected without its original, carries the same marker and serial number and is taken for it.
 
@@ -5,2 +6,2 @@
 know; or the known drive is connected too. The mockup shows the
-first case, after the first answer was chosen.
+first case, after the first answer was chosen and could not be carried out (E5).
```
