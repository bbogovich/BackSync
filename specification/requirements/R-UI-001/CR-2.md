---
id: R-UI-001.CR-2
target: R-UI-001
kind: revision
version: 0.4.21
date: 2026-12-26
issue: "#20"
summary: "as built (#20): setting up a task in four steps"
from: 35cfab8120ce
to: f4a8bb65b370
---

## Clauses

@ C1 edit
~ A-UI-1 MUST lead through purpose, folders, time and summary, in this order, with Back at each step {+after the first +}and nothing written to the user's folders before [-"Start", except the trial of R-CPY-003.C2.-]{+"Start".+}
@ C2 edit
~ A-UI-1 MUST show the comparison of R-SYN-002 when both folders of a "same" task contain [-files.-]{+files, after the folders and before the time.+}
@ C5 edit
~ "Help me choose" MUST lead by{+ at most+} three questions to one of the three [-purposes:-]{+purposes; until checkpoints can be saved, the answers that ask for one say so and name the backup as the closest:+} "Do you change files in both places?", "Do you want to be able to go back to an earlier date?", "Should the copy follow every change?".
@ C6 replace
- Cancel MUST leave no task and no marker behind.
+ Cancel, and a start that is refused or fails, MUST leave no task and no marker behind; a drive that the user has named stays known.

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -7,2 +7,2 @@
 For each purpose, the steps come in order, the summary has all its sentences with the friendly names, and only a "same" task with two filled folders shows the comparison.
-The three questions of "Help me choose" reach each purpose.
+The three questions of "Help me choose" reach each purpose; until checkpoints can be saved, the answers that ask for one reach the explanation instead.
--- a/TC-2.md
+++ b/TC-2.md
@@ -7,3 +7,3 @@
 Given a folder that does not fit, then Next is off and the missing amount is shown.
-When the user cancels at each step, then no marker and no task is left.
+When the user cancels at each step, or a folder is refused at "Start" after another has its marker, then no marker and no task is left.
 Given the typed path \\nas\documents, then that folder is chosen; in the next task "NAS" is offered by name. A path that cannot be opened is refused with the reason.
```
