---
id: R-CPY-002.CR-3
target: R-CPY-002
kind: correction
version: 0.4.24
date: 2026-12-27
issue: "#35"
summary: "audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded"
from: 6a55503463f2
to: 110380eead71
---

## Clauses

@ C3 edit
~ A-COPY-1 MUST delete set-aside files older than the task's keepDays once a day while the place is [-present.-]{+present; for a file that a first match replaced (C10) or that bringing a file back set aside (C6), the keepDays stored with it count.+}
@ C4 edit
~ With keepDays 0, A-COPY-1 MUST remove and replace directly, {+except where C6, C10, R-SAF-001.C4 or "Put them back" (R-SAF-002.C7) keeps the file for 30 days, +}and A-UI-1 MUST warn when this is chosen.

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -9 +9,5 @@
 **Verification.** Core tests with a fake clock.
+
+**What keeps to the task's days.** The confirmed first run of a backup (R-BAK-001.C7) and a large change that the user goes ahead with (R-SAF-002.C6) are runs like any other: what they replace or remove is kept for keepDays, and not at all with 0. The text shown before each says so.
+
+**Not yet as required (bug #43).** In a task that keeps files for 7 days, what an answer to a file question or "Put them back" sets aside is deleted after 7 days, not 30. The first-match and file-question dialogs name the task's days, or say that nothing can be brought back, although 30 days are kept.
```
