---
id: R-BAK-001.CR-1
target: R-BAK-001
kind: correction
version: 0.4.8
date: 2026-12-26
issue: "#8"
summary: "as built (#8): the first-run answer, conflicts, what stays, folder times, and the state on Home"
from: 7c29b9f2c965
to: 18f8e8a33062
---

## Clauses

@ C4 edit
~ A-CORE-1 MUST plan to remove each file{+ and folder+} from the destination that the original does not [-have.-]{+have, except what C10 leaves alone.+}
@ C6 edit
~ The destination MUST hold ordinary files and folders with the original's names, sizes and modified [-times.-]{+times, within 2 seconds; a change of only upper or lower case in a name is not carried over, and the time of the chosen folder itself is not set.+}
@ C7 edit
~ On the first run into a folder that holds files, A-CORE-1 MUST keep those with equal contents, and MUST raise a question that names the number of files to be replaced or removed, whatever their [-number.-]{+number; when that number is 0 it asks nothing. Before the answer nothing in the destination is changed.+}
@ C9 insert after C8
+ The answer to C7 MUST cover only the files it was asked about, with the size and time they had then; when the run finds another file to replace or remove, it asks again. The answer is not stored: after a restart of BackSync the question is asked again, until a run has matched the two folders.
@ C10 insert after C9
+ Nothing MUST be changed or removed in the destination at or below a path that was skipped or left out on either side (R-SCN-001), or that has two names on one side that differ only in case; the folders above it stay.
@ C11 insert after C10
+ When a path is a file on one side and a folder on the other, A-CORE-1 MUST clear the one in the destination first and then copy the original; a folder that has to stay (C10) is reported as skipped instead.
@ C12 insert after C11
+ A-CORE-1 MUST look at a path again on both sides directly before each action on it, and MUST leave it to the next run when it differs from the scan or has become online-only.
@ C13 insert after C12
+ A-CORE-1 MUST set the times of folders last; one that cannot be set MUST NOT count as a failure, and is tried again by the next run.

## Files

```diff
--- /dev/null
+++ b/TC-4.md
@@ -0,0 +1,12 @@
+---
+id: TC-4
+title: The answer, conflicts and what stays
+verifies: [C9, C10, C11, C12, C13]
+---
+
+Given an answer for 2 files and a third file that appeared in the destination since, then the run asks again and nothing is changed.
+Given a first run that is cut off, then the next run finishes it without removing anything that was not agreed.
+Given a link, an online-only file, an unreadable folder or a left-out name on one side, then what has this path in the backup stays, with the folders above it.
+Given a file in the original and a folder of the same name in the backup, and the reverse, then they change places; when the folder holds something that stays, it is reported as skipped.
+Given a file that changes or becomes online-only between the scan and its copy, then it is skipped, and the next run copies it.
+Given folders whose times differ, then their times are equal after the run.
```
