---
id: R-PLC-004.CR-2
target: R-PLC-004
kind: correction
version: 0.4.22
date: 2026-12-26
issue: "#21"
summary: "as built (#21): when hints lead to a run, pauses after failures, and watched folders on a drive"
from: 8b4ecba649ec
to: 0689d063c4f5
---

## Clauses

@ C9 edit
~ While no work uses a [-drive,-]{+drive and no folder of an automatic task is watched on it,+} BackSync MUST NOT keep a handle on it, and while Windows is asked to eject it, no look at the places may read from it.

## Files

```diff
--- a/TC-2.md
+++ b/TC-2.md
@@ -12,3 +12,4 @@
 Given a look at the places while Windows is asked to eject, then the look waits and reads nothing from the drive.
+Given a watched folder on a drive with nothing being copied, when the user unplugs the drive or Windows announces its removal, then the watcher is closed before Windows is asked or answered; when the drive is not released, it is watched again.
 
-Automated in `tests/BackSync.Core.Tests/DriveWorkTests.cs`, with a made-up Windows and clock.
+Automated in `tests/BackSync.Core.Tests/DriveWorkTests.cs` and `ChangeFinderTests.cs`, with a made-up Windows and clock.
--- a/prose.md
+++ b/prose.md
@@ -2,3 +2,3 @@
 
-**Rationale.** A folder watcher holds the drive open. Windows announces a removal so that programs can let go; an app that ignores this blocks the user.
+**Rationale.** A folder watcher holds the drive open. Windows announces a removal so that programs can let go; an app that ignores this blocks the user. Watching the folder of an automatic task counts as work on its drive: it ends as soon as the drive is asked for, and begins again when the drive has arrived again or was not released.
 
```
