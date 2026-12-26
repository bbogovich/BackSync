---
id: R-PLC-001.CR-1
target: R-PLC-001
kind: correction
version: 0.4.4
date: 2026-12-26
issue: "#4"
summary: "as built (#4): copied and damaged markers, places without a marker, who writes the marker, and the away state of Home"
from: d667b2d108a6
to: cea92f28582e
---

## Clauses

@ C7 insert after C6
+ A-PLACE-1 MUST refuse a folder whose marker belongs to a known place that is still present at another path.
@ C8 insert after C7
+ A-PLACE-1 MUST treat a marker that holds no valid placeId as missing, and MUST treat a place whose marker cannot be read for another reason as away.

## Files

```diff
--- /dev/null
+++ b/TC-4.md
@@ -0,0 +1,10 @@
+---
+id: TC-4
+title: Copied and damaged markers
+verifies: [C7, C8]
+---
+
+Given a place that is present, when a copy of its folder, with the marker in it, is chosen, then it is refused with the reason "known elsewhere".
+When the first folder is gone and the other one is chosen, then it is accepted as the same place at its new path.
+Given a marker with text that is no placeId, when the folder is chosen, then it gets a new marker.
+Given a marker that another program holds open, when the place is looked for, then it is away and its marker is not replaced.
--- a/prose.md
+++ b/prose.md
@@ -4,2 +4,4 @@
 
+A folder copied by hand in Explorer takes its marker along. Two folders would then claim to be the same place, so the copy is refused while the first is there. When the first is gone, the folder was moved, and the place follows it.
+
 **Verification.** Core tests use made-up places; a manual test covers the real NAS.
```
