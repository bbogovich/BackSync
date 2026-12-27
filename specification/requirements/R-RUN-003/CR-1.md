---
id: R-RUN-003.CR-1
target: R-RUN-003
kind: revision
version: 0.4.32
date: 2026-12-27
issue: "#29"
summary: "as built (#29): what the preview asks first, what it cannot know, when it gives way; not offered for checkpoints"
from: 8a494e90f34e
to: 3bac347dcaca
---

## Clauses

@ C4 insert after C3
+ What a run would ask before it changes anything MUST be shown as a question, and its files MUST NOT be counted as copied, replaced or removed. A preview, and a run started from it, MUST NOT count as an answer.
@ C5 insert after C4
+ After the first match a preview MUST NOT read the contents of files; what only the run can find out by reading MUST be shown as not known yet.
@ C6 insert after C5
+ A preview MUST give way to a run that waits for its folders or their drives, and end when a drive is to be unplugged or the user stops it.

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -3,3 +3,3 @@
 title: The same plan
-verifies: [C1, C2, C3]
+verifies: [C1, C2, C3, C4, C5, C6]
 ---
@@ -8 +8,4 @@
 Given a file added after the preview, then the run copies it too.
+Given a first match or a large change, then the preview shows the question, and the run after it still asks.
+Given new files of equal size on both sides, then the preview opens neither and shows them as to be compared.
+Given a run that waits for a folder of the preview, then the run goes first and the preview begins again.
```
