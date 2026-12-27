---
id: SCR-PLACE-01.CR-4
target: SCR-PLACE-01
kind: revision
version: 0.3.26
date: 2026-12-27
issue: "#28"
summary: "as built (#28): checking a drive, what counts as damaged, copying again, giving way, the reminder"
pins: [definition@0.4.3]
from: 15d757f71306
to: a93b6f41c748
---

## Clauses

@ E4 replace
- Check this drive | — | reads every backed-up file and compares it; can be stopped and continued
+ Check this drive | on the card of a connected drive or NAS with a backup or checkpoint; "Check this place" on a NAS, "Stop" while it runs, "Go on" after a check that is not complete | reads every backed-up file and compares it; can be stopped and continued; beside it "Last checked 2 October", or from when to when if it took more than a day, or "Never checked"; the date is there also when the drive is away; below it the result as one sentence, and when files are damaged that the history names them (SCR-HIST-01.E4); a sentence above the cards says what a check reads and what it cannot tell
@ S12 insert after S11
+ state checking: after E4 → "Reading: 1,204 of 41,102 files, 12 GB of 310 GB"
@ S13 insert after S12
+ state waiting: a run or restore needs the drive → "Waiting. Something else is using it, and the check goes on after that."
@ S14 insert after S13
+ state check not complete: stopped, or the drive went away → from which day it is, how many files are done, and "Go on"; for a drive that went away or was released also why it ended

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -6,2 +6,3 @@
   HStack { Text("Drives and places").font(.title2).bold(); Spacer(); Button("Add a drive", icon: "plus").id("E5") }.frame(width: 742)
+  Text("A check reads every file of the backups and checkpoints. Folders that are kept the same are not checked.").foregroundStyle(.secondary).frame(width: 742, alignment: .leading)
   Panel {
@@ -11,2 +12,3 @@
     HStack(spacing: 8) { Button("Unplug").id("E3"); Button("Check this drive").id("E4"); Text("Last checked 2 October").foregroundStyle(.secondary) }
+    Text("41,102 files read, all fine.")
   }
@@ -17,2 +19,3 @@
     Text("Used by: Family photos, Documents")
+    Text("Last checked 2 May").foregroundStyle(.secondary)
   }
@@ -22,2 +25,3 @@
     Text("Used by: Documents, Family photos")
+    HStack(spacing: 8) { Button("Check this place"); Text("Never checked").foregroundStyle(.secondary) }
   }
```
