---
id: DLG-SETUP-05.CR-3
target: DLG-SETUP-05
kind: correction
version: 0.3.19
date: 2026-12-27
issue: "#35"
summary: "design audit: corrected to the app as built (#35)"
pins: [definition@0.4.2]
from: bdf31209f0d9
to: 8e274b048120
---

## Clauses

@ E1 replace
- What BackSync will do | the answers given | two to four full sentences with the friendly names, among them the answer of DLG-SETUP-04; until BackSync does it by itself, also that only the first run starts by itself
+ What BackSync will do | the answers given | two to four full sentences with the friendly names: what is copied where and when, for an automatic task that a place which is not connected is brought up to date the next time it is, and the answer of DLG-SETUP-04
@ S2 insert after S1
+ state not started: the task could not be set up although no folder is to blame → "BackSync could not set up “Family photos”. Try again.", and nothing was created

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -7,3 +7,3 @@
     Text("What BackSync will do").bold()
-    Text("Whenever something changes in “Family photos” on nas, BackSync copies it to “Family photos” on Home drive and “Family photos” on Off-site drive. A place that is not connected is brought up to date the next time it is. This version of BackSync makes only the first run by itself. Until a later version does the rest, click Update now on Home after changes.").frame(width: 640, alignment: .leading)
+    Text("Whenever something changes in “Family photos” on nas, BackSync copies it to “Family photos” on Home drive and “Family photos” on Off-site drive. A place that is not connected is brought up to date the next time it is.").frame(width: 640, alignment: .leading)
   }
```
