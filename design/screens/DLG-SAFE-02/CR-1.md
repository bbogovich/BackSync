---
id: DLG-SAFE-02.CR-1
target: DLG-SAFE-02
kind: revision
version: 0.3.15
date: 2026-12-26
issue: "#18"
summary: "as built (#18): unusually large changes are held, answered for each drive, and can be put back"
pins: [definition@0.4.1]
from: ecc5271f9000
to: 6b9cd7501c05
---

## Clauses

@ E1 edit
~ What happened | the held run | "340 of 500 files are gone from [-Family-]{+“C:\Users\Anna\Family+} [-photos-]{+photos”.",+} [-on-]{+then that+} the [-laptop"-]{+backup still has them and was not changed+}
@ E2 edit
~ Examples | the held run | the folders concerned with their [-numbers;-]{+numbers, the most files first; the first five, then+} "Show [-all"-]{+all 13 folders"; files directly in the chosen folder are "Not in a folder"+}
@ E4 edit
~ Put them back | — | copies the files from the [-other side-]{+backup+} to where they are missing or changed
@ E6 insert after E5
+ What else to know | the held run | that removed and replaced files are kept for 30 days and where; in S4 also what cannot be put back here
@ S1 edit
~ state many changed: files were [-replaced-]{+changed,+} [-rather-]{+alone+} [-than-]{+or+} [-removed-]{+besides others that are gone+} → "340{+ of 500+} files were changed [-at-]{+in+} [-once.-]{+“…”.",+} [-If-]{+and "If+} you did not do this, do not go ahead and have the [-laptop-]{+computer+} [-checked."-]{+checked."; E3 reads "Replace 340 files in the backup"+}
@ S2 edit
~ state original empty: → [-"Family-]{+"“C:\Users\Anna\Family+} [-photos-]{+photos”+} is empty. BackSync has stopped to make sure this is intended."
@ S3 insert after S2
+ state gone and changed: both at once → E1 has both numbers, and E3 reads "Remove 300 and replace 40 files in the backup"
@ S4 insert after S3
+ state earlier changes: runs of the last hour had removed or replaced other files already → E6 says how many, that "Put them back" does not bring them back, and where they are
@ I1 edit
~ entry: the notification, or [-the-]{+"See+} [-attention-]{+what+} [-bar-]{+changed…"+} on SCR-HOME-01
@ I2 replace
- after "Put them back" the task continues normally
+ after "Put them back" the task continues normally; when a file could not be put back, SCR-HOME-01 says so and the task keeps waiting
@ I3 insert after I2
+ E3 starts the run; when more has changed meanwhile, it can ask again
@ I4 insert after I3
+ an answer that is given during a run waits for its end
@ A1 edit
~ the default button is the one that changes [-nothing-]{+nothing; it has the focus at the start, and Esc does the same+}

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -6,4 +6,5 @@
   Text("Did you mean to remove 340 files?").font(.title2).bold()
-  InfoBar("340 of 500 files are gone from Family photos on the laptop", message: "The backup on Home drive still has them. BackSync has not changed it.", severity: .warning, isClosable: false).frame(width: 672).id("E1")
+  InfoBar("340 of 500 files are gone from “C:\\Users\\Anna\\Family photos”.", message: "The backup “Home drive” still has them. BackSync has not changed it.", severity: .warning, isClosable: false).frame(width: 672).id("E1")
   Table(columns: ["Folder", "Files gone"], rows: [["2024", "212"], ["2025", "120"], ["Scans", "8"]]).frame(width: 672).id("E2")
+  Text("If you go ahead, removed and replaced files are kept for 30 days in the hidden folder “.backsync\\removed” of the backup.").foregroundStyle(.secondary).frame(width: 672).id("E6")
   HStack(spacing: 8) {
```
