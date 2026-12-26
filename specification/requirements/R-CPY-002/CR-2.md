---
id: R-CPY-002.CR-2
target: R-CPY-002
kind: correction
version: 0.4.17
date: 2026-12-26
issue: "#17"
summary: "as built (#17): what the answer covers, when a first match asks and when it is completed, files against folders, and 30 days for what it replaces"
from: 0cb1337792b0
to: 6a55503463f2
---

## Clauses

@ C10 insert after C9
+ A-COPY-1 MUST set aside what a first match (R-SYN-002) replaces and keep it for at least 30 days, also when keepDays is less.

## Files

```diff
--- a/TC-2.md
+++ b/TC-2.md
@@ -3,3 +3,3 @@
 title: Time and room
-verifies: [C3, C4, C5, C9]
+verifies: [C3, C4, C5, C9, C10]
 ---
@@ -9,2 +9,3 @@
 Given a task that is gone or keeps nothing now, then its files are deleted after the days stored with them.
+Given a file that a first match replaced in a task that keeps files for less than 30 days or not at all, then it is there after 30 days and gone after 31.
 Given a full drive, then no set-aside file is deleted without the user's answer, and an offer names the oldest files that suffice, or none when they do not.
```
