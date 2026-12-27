---
id: DLG-SETUP-05.CR-2
target: DLG-SETUP-05
kind: revision
version: 0.3.17
date: 2026-12-26
issue: "#20"
summary: "as built (#20): setting up a task in four steps"
pins: [definition@0.4.1]
from: 028fd064dda1
to: bdf31209f0d9
---

## Clauses

@ E1 edit
~ What BackSync will do | the answers given | two to four full sentences with the friendly [-names-]{+names, among them the answer of DLG-SETUP-04; until BackSync does it by itself, also that only the first run starts by itself+}
@ E4 edit
~ The first run | the comparison or the size | number of [-files, size,-]{+files+} and{+ size;+} the time [-as-]{+left+} [-an-]{+is+} [-estimate-]{+shown on SCR-HOME-01+} once copying has begun
@ S1 edit
~ state checkpoint:{+ only once checkpoints can be saved+} → "Each checkpoint needs the full 212 GB"
@ I3 insert after I2
+ "Start" that is refused, because something changed since the folders were looked at → back to DLG-SETUP-02 with the reason at the folder it concerns; nothing was created

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -7,3 +7,3 @@
     Text("What BackSync will do").bold()
-    Text("Whenever something changes in Family photos on the NAS, BackSync copies it to Home drive and Off-site drive. A drive that is not connected is brought up to date the next time you plug it in.").frame(width: 640, alignment: .leading)
+    Text("Whenever something changes in “Family photos” on nas, BackSync copies it to “Family photos” on Home drive and “Family photos” on Off-site drive. A place that is not connected is brought up to date the next time it is. This version of BackSync makes only the first run by itself. Until a later version does the rest, click Update now on Home after changes.").frame(width: 640, alignment: .leading)
   }
@@ -17,6 +17,6 @@
     Text("What BackSync will never do").bold()
-    Text("BackSync will never change or delete anything in Family photos on the NAS.").frame(width: 640, alignment: .leading)
+    Text("BackSync will never change or delete anything in “Family photos” on nas.").frame(width: 640, alignment: .leading)
   }
   .id("E3")
-  Text("First run: 41,870 files, 212 GB for each drive.").foregroundStyle(.secondary).id("E4")
+  Text("First run: 41,870 files, 212 GB for each place.").id("E4")
 }
```
