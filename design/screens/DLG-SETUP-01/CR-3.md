---
id: DLG-SETUP-01.CR-3
target: DLG-SETUP-01
kind: revision
version: 0.3.21
date: 2026-12-27
issue: "#23"
summary: "as built (#23): checkpoints are saved on request, listed and deleted by the user; unfinished ones are removed"
pins: [definition@0.4.3]
from: 8ca6750c60a9
to: 2a4efa6b0d43
---

## Clauses

@ meta.h
- 568
+ 664
@ E3 edit
~ Save a checkpoint | [-hidden until checkpoints can be saved-]{+—+} | "A copy of today's files that never changes. Use it to get old versions back later."
@ E4 edit
~ Help me choose | — | asks up to three short questions, each with two buttons for the answer, and ends by choosing one of the [-choices; an answer that asks for a checkpoint explains, until these can be saved, that a backup comes closest-]{+choices+}

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -23,2 +23,3 @@
   Choice(icon: "arrow.right", title: "Keep a backup up to date", text: "A copy that always looks like the original. Files you delete are deleted from the copy too, and can be brought back for 30 days.", on: true).id("E2")
+  Choice(icon: "camera", title: "Save a checkpoint", text: "A copy of today’s files that never changes. Use it to get old versions back later.").id("E3")
   Button("Help me choose").id("E4")
--- a/prose.md
+++ b/prose.md
@@ -1,3 +1 @@
 The only question whose answer changes what happens to files.
-
-The picture shows the dialog without E3, as it is until checkpoints can be saved.
```
