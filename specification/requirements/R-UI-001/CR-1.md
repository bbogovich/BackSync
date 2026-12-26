---
id: R-UI-001.CR-1
target: R-UI-001
kind: revision
version: 0.4.1
date: 2026-12-25
issue: "#33"
summary: Choose a NAS folder by its network path (#33)
from: 1e720bbaa6d5
to: 35cfab8120ce
---

## Clauses

@ C7 insert after C6
+ "Choose…" MUST accept a typed or pasted network path, and MUST offer the NAS by name once one of its folders has been used.

## Files

```diff
--- a/TC-2.md
+++ b/TC-2.md
@@ -2,4 +2,4 @@
 id: TC-2
-title: Refusal and cancel
-verifies: [C4, C6]
+title: Refusal, cancel and network paths
+verifies: [C4, C6, C7]
 ---
@@ -8 +8,2 @@
 When the user cancels at each step, then no marker and no task is left.
+Given the typed path \\nas\documents, then that folder is chosen; in the next task "NAS" is offered by name. A path that cannot be opened is refused with the reason.
```
