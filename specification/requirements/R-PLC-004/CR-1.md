---
id: R-PLC-004.CR-1
target: R-PLC-004
kind: correction
version: 0.4.12
date: 2026-12-26
issue: "#12"
summary: "as built (#12): releasing a drive, from the window, the menu and Windows"
from: 0b79ab2ed366
to: 8b4ecba649ec
---

## Clauses

@ C6 insert after C5
+ When Windows announces the removal of a drive, A-RUN-1 MUST give up the current file at once, and A-WIN-1 MUST answer Windows within 5 seconds.
@ C7 insert after C6
+ Unplugging MUST cover every partition on the same device.
@ C8 insert after C7
+ BackSync MUST use a drive again when its release was refused or failed, when the announced removal is cancelled, and when the drive is still there 30 seconds after the announcement.
@ C9 insert after C8
+ While no work uses a drive, BackSync MUST NOT keep a handle on it, and while Windows is asked to eject it, no look at the places may read from it.
@ C10 insert after C9
+ When the work on the drive has not ended 10 seconds after the current file was given up, BackSync MUST NOT ask Windows, and MUST report the drive as still in use.

## Files

```diff
--- /dev/null
+++ b/TC-2.md
@@ -0,0 +1,14 @@
+---
+id: TC-2
+title: Announcements, refusals and other partitions
+verifies: [C4, C6, C7, C8, C9, C10]
+---
+
+Given a run on a drive, when Windows announces its removal, then the current file is given up, the handles are closed before the answer, and nothing touches the drive afterwards.
+Given work that does not end, when Windows announces the removal, then the answer comes after 5 seconds.
+Given work that has not ended 10 seconds after the current file was given up, then Windows is not asked and the drive counts as in use.
+Given two partitions on one device and a run on each of them and on another drive, when one partition is unplugged, then only the runs on that device stop.
+Given a refused or failed eject, a cancelled removal, or a drive still listed 30 seconds after the announcement, then a run can start on it again.
+Given a look at the places while Windows is asked to eject, then the look waits and reads nothing from the drive.
+
+Automated in `tests/BackSync.Core.Tests/DriveWorkTests.cs`, with a made-up Windows and clock.
```
