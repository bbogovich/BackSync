---
id: R-SAF-001.CR-2
target: R-SAF-001
kind: revision
version: 0.4.25
date: 2026-12-27
issue: "#43"
summary: "as built (#43): what an answer or 'Put them back' sets aside keeps its own days, 30 at least, and the texts say so"
from: d77325eec248
to: a48737ce05df
---

## Clauses

(none)

## Files

```diff
--- a/TC-2.md
+++ b/TC-2.md
@@ -7,2 +7,3 @@
 For "first", "second", "both" and "delete", both sides hold the expected files and the rest is set aside.
+Given a task that keeps files for 7 days, then what "first", "second" and "delete" set aside is there after 30 days and gone after 31.
 Given a version that changed after the question was shown, then the answer is not carried out and the question shows the new state.
--- a/TC-3.md
+++ b/TC-3.md
@@ -3,3 +3,3 @@
 title: Nothing recommended
-verifies: [C8]
+verifies: [C4, C8]
 ---
@@ -7 +7,2 @@
 The dialog's model gives both versions the same emphasis, no button is the default, and the focus starts on the file name.
+Given a task that keeps files for 7 days or not at all, then the dialog says that what is not kept can be brought back for 30 days; with 90 days it says 90.
```
