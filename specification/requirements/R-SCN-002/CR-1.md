---
id: R-SCN-002.CR-1
target: R-SCN-002
kind: correction
version: 0.4.22
date: 2026-12-26
issue: "#21"
summary: "as built (#21): when hints lead to a run, pauses after failures, and watched folders on a drive"
from: 941ebea0cfa4
to: d3575d061370
---

## Clauses

@ C4 edit
~ A-RUN-1 MUST run a full scan of a link with a network place [-every -]15 [-minutes,-]{+minutes after the start of the last one,+} or [-every-]{+after+} ten times the duration of the last scan when that is longer.
@ C5 edit
~ A-RUN-1 MUST run a full scan of every other link [-every -]6 [-hours.-]{+hours after the start of the last one.+}
@ C7 insert after C6
+ While other hinted paths of a link are still changing, A-RUN-1 MUST wait for them no longer than 30 seconds after the first one has come to rest.
@ C8 insert after C7
+ A hint MUST NOT lead to a run when the file is as the link's last run left it, when its name is one that scans leave out, or when only the time of a folder has changed.
@ C9 insert after C8
+ After a watcher was lost within a minute of its start, and after a run that an error ended, A-RUN-1 MUST wait 1 minute before the next full scan, and 1 minute longer for each time in a row, up to 15.
@ C10 insert after C9
+ A folder that cannot be watched, and a drive whose removal Windows does not announce to BackSync, MUST be covered by full scans alone.
@ C11 insert after C10
+ A paused task MUST NOT be watched, and its links MUST get a full scan when the pause ends.
@ C12 insert after C11
+ A run that the user stopped MUST NOT be repeated before the next regular full scan, unless a new change is hinted.

## Files

```diff
--- /dev/null
+++ b/TC-4.md
@@ -0,0 +1,14 @@
+---
+id: TC-4
+title: No needless runs, and no missed ones
+verifies: [C7, C8, C9, C10, C11, C12]
+---
+
+Given a file that never rests and another that does, then a run starts 30 seconds after the other has come to rest.
+Given a run that copies in both directions, then the notices about its own copies, about `.backsync` and about left-out names lead to no run.
+Given a watcher that is lost each time as soon as it starts, or a run that always ends with an error, then the pause before the next one grows by a minute, up to 15.
+Given a folder that cannot be watched, or a drive whose removal is not announced, then it has no watcher and its changes arrive with the next full scan.
+Given a task that is paused, then it has no watcher, and it gets a full scan when the pause ends.
+Given a run that the user stopped, then nothing starts before the next regular full scan.
+
+Automated, like TC-1 to TC-3, in `tests/BackSync.Core.Tests/ChangeFinderTests.cs`, with made-up notices, drives and clock.
--- a/prose.md
+++ b/prose.md
@@ -4,2 +4,4 @@
 
+A hint leads to an ordinary run, which scans both sides and decides from that. What BackSync writes itself is noticed too; it is recognised by comparing the file with what both sides last agreed on, so that a run does not cause the next one. A file that is written without a break, such as a log, would hold up all the others, so there is a limit to the wait.
+
 **Verification.** Core tests with a fake clock and fake notices.
```
