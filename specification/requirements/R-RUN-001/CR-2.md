---
id: R-RUN-001.CR-2
target: R-RUN-001
kind: correction
version: 0.4.24
date: 2026-12-27
issue: "#35"
summary: "audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded"
from: 02f86debc2ae
to: e642a34f4eab
---

## Clauses

(none)

## Files

```diff
--- /dev/null
+++ b/TC-2.md
@@ -0,0 +1,9 @@
+---
+id: TC-2
+title: Battery with two folders kept the same
+verifies: [C6]
+---
+
+Given two folders kept the same, 15% on battery and an automatic run, then a 200 MB file new on one side waits and a 1 MB file is copied; a "both" answer where one version is 200 MB copies and renames nothing and the question stays with its answer. A run that nothing puts off carries both out.
+
+No automated test yet: issue #44.
```
