---
id: DLG-SETUP-03.CR-5
target: DLG-SETUP-03
kind: revision
version: 0.3.22
date: 2026-12-27
issue: "#24"
summary: "as built (#24): checkpoints repeat every week, month or three months; pace after a failure, low battery, reminder"
pins: [definition@0.4.3]
from: f17de8bec6d7
to: 2c5816358c52
---

## Clauses

@ E2 edit
~ Repeat | — | only for a checkpoint: "Only when I [-ask";-]{+ask", which is chosen to start with,+} "Every week", "Every month" and "Every 3 [-months"-]{+months";+} [-are-]{+each+} [-hidden-]{+says+} [-until-]{+when+} [-checkpoints-]{+a+} [-can-]{+checkpoint+} [-be-]{+is+} [-repeated-]{+saved+}

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -1 +1,3 @@
 The suggested answers suit most people; Next can be clicked at once.
+
+The picture shows a backup. For a checkpoint the page has only the four choices of E2, in the same form as E1. "Only when I ask" comes first because each checkpoint is a full copy: a drive fills by itself only when the user chose that.
```
