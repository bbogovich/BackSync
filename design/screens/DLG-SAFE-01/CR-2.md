---
id: DLG-SAFE-01.CR-2
target: DLG-SAFE-01
kind: correction
version: 0.3.19
date: 2026-12-27
issue: "#35"
summary: "design audit: corrected to the app as built (#35)"
pins: [definition@0.4.2]
from: e296c96292a2
to: 45ead284c693
---

## Clauses

@ E8 insert after E7
+ Kept versions | the task's kept files | a sentence under the versions says for how many days what is not kept can be brought back

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -31,3 +31,3 @@
   .id("E4")
-  Text("What you do not keep can be brought back for 30 days.")
+  Text("What you do not keep can be brought back for 30 days.").id("E8")
   HStack(spacing: 8) { CheckBox("Do the same for the other 2 files").id("E7"); Spacer(); Button("Decide later").id("E6"); Button("Keep both").id("E5") }.frame(width: 672)
```
