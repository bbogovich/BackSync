---
id: R-UI-002.CR-1
target: R-UI-002
kind: revision
version: 0.4.16
date: 2026-12-26
issue: "#16"
summary: "as built (#16): texts name the place, a notification before a question, and what the log leaves out"
from: d1ca8729b959
to: a6b97a9f3e3c
---

## Clauses

@ meta.design
- [UXR-GEN-001, UXR-GEN-002, UXR-GEN-003, UXR-GEN-004]
+ [UXR-GEN-001, UXR-GEN-002, UXR-GEN-003, UXR-GEN-004, DLG-HOME-02]
@ C7 insert after C6
+ Of an unexpected error the log MUST hold its kind, its numbers and where in the code it arose, and MUST NOT hold its text or the name of a file, a folder or a person.

## Files

```diff
--- /dev/null
+++ b/TC-3.md
@@ -0,0 +1,7 @@
+---
+id: TC-3
+title: What the log leaves out
+verifies: [C7]
+---
+
+Given an error whose text and cause name a person and a file, when it is written to the log, then the log has the kinds, the number and the method, and neither name.
```
