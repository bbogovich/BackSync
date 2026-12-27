---
id: SCR-HIST-01.CR-2
target: SCR-HIST-01
kind: revision
version: 0.3.26
date: 2026-12-27
issue: "#28"
summary: "as built (#28): checking a drive, what counts as damaged, copying again, giving way, the reminder"
pins: [definition@0.4.3]
from: 1af4d61b6c32
to: 094034d12bb4
---

## Clauses

@ E4 replace
- Check result | the last check of a drive | "41,870 files read, all fine", or the list of damaged files with "Copy them again"; not built yet (R-HLT-003)
+ Check result | the latest check, and that of every other drive with damaged files | "41,870 files read, all fine", with how many could not be compared; or how many are damaged or missing and a table with "File", "Where" and "What is wrong", with "Copy them again" when a file of a backup is among them; files of a checkpoint are only named, and a sentence says why; afterwards how many were copied, and a table of those that were left, each with the reason; a check that is not complete says so and lists what it found so far

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -18,3 +18,11 @@
   Text("Writes the entries that are listed here as plain text, for someone who helps you. The text contains names of files and folders.").frame(width: 742, alignment: .leading)
-  InfoBar("Home drive was checked on 2 October", message: "41,102 files read, all fine.", severity: .success, isClosable: false).frame(width: 742).id("E4")
+  VStack(alignment: .leading, spacing: 8) {
+    Text("Home drive was checked on 2 October 2026").bold()
+    Text("41,102 files checked. 2 are damaged or missing.")
+    Table(columns: ["File", "Where", "What is wrong"], rows: [["Lake\\IMG_2041.jpg", "Backup “Family photos”", "Its contents are not what was copied."], ["Letters\\Tax.docx", "Checkpoint of 1 September 2026, 20:15, “Letters”", "It is missing."]]).frame(width: 742)
+    Text("Files of a checkpoint are not copied again: the originals may have changed since it was taken.").foregroundStyle(.secondary)
+    Button("Copy them again")
+    Text("Only files whose original is still the same as at the backup are copied. A damaged file is set aside first.").foregroundStyle(.secondary)
+  }
+  .id("E4")
 }
```
