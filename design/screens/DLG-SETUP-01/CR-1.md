---
id: DLG-SETUP-01.CR-1
target: DLG-SETUP-01
kind: revision
version: 0.3.17
date: 2026-12-26
issue: "#20"
summary: "as built (#20): setting up a task in four steps"
pins: [definition@0.4.1]
from: 32c8ffc8b6a3
to: 823f2d74df1d
---

## Clauses

@ E3 edit
~ Save a checkpoint | [-—-]{+hidden until checkpoints can be saved+} | "A copy of today's files that never changes. Use it to get old versions back later."
@ E4 replace
- Help me choose | — | three short questions that end at one of the choices
+ Help me choose | — | asks up to three short questions, each with two buttons for the answer, and ends by choosing one of the choices; an answer that asks for a checkpoint explains, until these can be saved, that a backup comes closest
@ I2 replace
- Next opens DLG-SETUP-02
+ Next opens DLG-SETUP-02, in the same window like every step
@ I3 insert after I2
+ a purpose clicked on SCR-HOME-01.S1 → the dialog opens with it chosen
@ A1 edit
~ the[- three-] choices are one group; arrow keys move between them, and the explanation is read with the name

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -23,4 +23,3 @@
   Choice(icon: "arrow.right", title: "Keep a backup up to date", text: "A copy that always looks like the original. Files you delete are deleted from the copy too, and can be brought back for 30 days.", on: true).id("E2")
-  Choice(icon: "camera", title: "Save a checkpoint", text: "A copy of today's files that never changes. Use it to get old versions back later.").id("E3")
-  HyperlinkButton("Help me choose").id("E4")
+  Button("Help me choose").id("E4")
 }
--- a/prose.md
+++ b/prose.md
@@ -1 +1,3 @@
 The only question whose answer changes what happens to files.
+
+The picture shows the dialog without E3, as it is until checkpoints can be saved.
```
