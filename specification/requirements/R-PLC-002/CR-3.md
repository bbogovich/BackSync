---
id: R-PLC-002.CR-3
target: R-PLC-002
kind: correction
version: 0.4.24
date: 2026-12-27
issue: "#35"
summary: "audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded"
from: b327812a301e
to: cf844d5f8f62
---

## Clauses

(none)

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -28 +28,5 @@
 **Verification.** A table-driven test covers every row; a manual test uses two real drives.
+
+**A copy of a whole drive.** A sector-by-sector copy of a known drive carries its marker and partition serial number.
+Connected together with the original it is one of two drives with the same driveId (C5). Connected alone it is
+recognised as the original (C2), also when its case reports another hardware serial number.
```
