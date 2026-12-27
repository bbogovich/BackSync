---
id: DLG-SETUP-03.CR-3
target: DLG-SETUP-03
kind: correction
version: 0.3.19
date: 2026-12-27
issue: "#35"
summary: "design audit: corrected to the app as built (#35)"
pins: [definition@0.4.2]
from: efb172c1d026
to: fc9f2827f37c
---

## Clauses

@ E1 edit
~ Automatically or Only when I ask | — | "Automatically" copies changes whenever the places are connected; with "Only when I ask" [-only-]{+nothing starts by itself,+} the first run [-starts by itself-]{+included+}

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -7,3 +7,3 @@
     RadioButton("Automatically", checked: true)
-    Text("Copies changes whenever the places are connected. This version of BackSync makes only the first run by itself. Until a later version does the rest, click Update now on Home after changes.").frame(width: 640, alignment: .leading)
+    Text("Copies changes whenever the places are connected.").frame(width: 640, alignment: .leading)
     RadioButton("Only when I ask")
```
