---
id: SCR-HIST-01.CR-1
target: SCR-HIST-01
kind: revision
version: 0.3.25
date: 2026-12-27
issue: "#27"
summary: "as built (#27): the history, its entries, the names it keeps and what is never deleted"
pins: [definition@0.4.3]
from: 99b731fe05b2
to: 1af4d61b6c32
---

## Clauses

@ E1 replace
- Search | — | finds runs and files by name
+ Search | — | "Search for a file" finds files by any part of their name or path, without regard to case, and runs by the name of their task, folder or drive; each file found is a row with what happened to it, so that the list reads as its story
@ E2 replace
- Filter | — | all, or only problems; one task or all
+ Filter | — | "Only problems": what was skipped, stopped, failed or had to wait; and one task or all, also tasks that were removed, by their last name
@ E3 edit
~ Entries | [-the-]{+what+} [-runs-]{+happened+} [-of-]{+in+} the last 90 days | [-time,-]{+a table with "When", "Task" and "What happened", one sentence each, the newest first; a dash when no+} task [-and-]{+is+} [-one-]{+concerned;+} [-sentence;-]{+choosing+} [-opening-]{+a+} [-an entry-]{+row+} lists its files{+ (E5)+}
@ E4 edit
~ Check result | the last check of a drive | "41,870 files read, all fine", or the list of damaged files with "Copy them [-again"-]{+again"; not built yet (R-HLT-003)+}
@ E5 insert after E4
+ Files of the chosen entry | the row chosen in E3 | the sentence of the entry, and under it one sentence for each file, with the reason for one that was skipped; for a checkpoint only the files that were left out, and a sentence says that the checkpoint holds the others
@ S3 insert after S2
+ state filtered: no entry fits E2 → "Nothing here fits what you chose above."
@ S4 insert after S3
+ state too many: more than 5,000 files have the name → a sentence says that only the latest were looked at, and to type more of the name
@ S5 insert after S4
+ state unreadable: → a sentence says so, and to open the page again
@ I1 replace
- entry: "History"
+ entry: "History" on SCR-HOME-01, in the same window, with Back at the top; the page shows what had happened when it was opened
@ I2 replace
- "Save as a file…" writes the shown entries as a text file, for someone who helps
+ "Save as a file…" asks for a place and writes the entries that are listed as plain text, each with its full date; a sentence says that the text contains names of files and folders; one that cannot be saved is told
@ A1 edit
~ entries are a list with the time [-first-]{+first; each row, and each file of E5, is read as one sentence+}

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -6,2 +6,3 @@
   Text("History").font(.title2).bold()
+  Text("What BackSync did during the last 90 days, and what happened to each file. Older entries are deleted.").frame(width: 742, alignment: .leading)
   HStack(spacing: 10) {
@@ -10,7 +11,9 @@
     CheckBox("Only problems").id("E2")
-    Spacer()
-    Button("Save as a file…")
   }
   .frame(width: 742)
-  Table(columns: ["When", "Task", "What happened"], rows: [["Today, 18:31", "Family photos", "Home drive updated: 412 copied, 1 removed, 2 skipped"], ["Today, 18:20", "Documents", "Caught up: 9 files to the NAS, 2 to the laptop"], ["Today, 18:19", "—", "The NAS can be reached again after 6 days"], ["19 December, 07:55", "Documents", "Budget.xlsx: you kept the laptop's version"], ["1 December, 20:15", "Family photos, monthly", "Checkpoint saved: 41,455 files, 3.1 GB new"]]).frame(width: 742).id("E3")
+  Table(columns: ["When", "Task", "What happened"], rows: [["Today, 18:31", "Family photos", "“Home drive” was updated: 412 copied, 1 removed, 2 skipped"], ["Today, 18:20", "Documents", "Caught up: 9 files to “NAS”, 2 to “Laptop”"], ["Today, 18:19", "—", "“NAS” can be reached again after 6 days"], ["19 December 2026, 07:55", "Documents", "“Budget.xlsx”: you kept the version in “Laptop”"], ["1 December 2026, 20:15", "Letters", "Checkpoint saved on “Blue drive”: 41,455 files"]]).frame(width: 742).id("E3")
+  Text("“Home drive” was updated: 412 copied, 1 removed, 2 skipped").bold()
+  Table(columns: ["Files of the chosen entry"], rows: [["“Lake\\IMG_2041.jpg” was copied to “Home drive”"], ["“Lake\\blurred.jpg” was removed from “Home drive”"]]).frame(width: 742).id("E5")
+  Button("Save as a file…")
+  Text("Writes the entries that are listed here as plain text, for someone who helps you. The text contains names of files and folders.").frame(width: 742, alignment: .leading)
   InfoBar("Home drive was checked on 2 October", message: "41,102 files read, all fine.", severity: .success, isClosable: false).frame(width: 742).id("E4")
```
