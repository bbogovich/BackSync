---
id: M-QUE-1.CR-3
target: M-QUE-1
kind: revision
version: 0.4.20
date: 2026-12-26
issue: "#19"
summary: "as built (#19): questions about files are stored, shown and answered, and an answer counts only for the versions shown"
from: 77482f8aef50
to: 2bd55322bb96
---

## Clauses

@ F5 edit
~ stateA: string · optional — size and time on the source side when [-asked-]{+asked; empty when nothing is there+}
@ F6 edit
~ stateB: string · optional — size and time on the destination side when [-asked-]{+asked; empty when nothing is there+}
@ I4 insert after I3
+ A question of kind twoVersions or editedAndDeleted MUST get a new questionId and lose its answer when a state changes, and MUST be removed once it is answered and carried out, or withdrawn

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -4 +4,4 @@
 drives with the same marker are one question of this kind; unplugging one of them answers it.
+
+A question about a file is stored until it is settled. Its id stands for the two versions that were shown, so an answer
+that names an old id is refused.
```
