---
id: R-RST-001.CR-1
target: R-RST-001
kind: correction
version: 0.4.28
date: 2026-12-27
issue: "#25"
summary: "as built (#25): C3 covers every file that could not be looked at and gives it as not known; the test cases name their tests"
from: 478f38e45f13
to: 34e3498910a8
---

## Clauses

@ C3 replace
- A-CHK-1 MUST NOT list files below a folder that cannot be read now as deleted.
+ A-CHK-1 MUST NOT list as deleted or changed a file that it could not look at, because the folder is away, cannot be read, is a link or is only online; it MUST give it as not known, with the reason.

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -6,2 +6,5 @@
 
-Given one file each that was deleted, changed, touched without a change, and hidden in an unreadable folder, then the lists hold one deleted and one changed file.
+Given one file each that was deleted, changed, touched without a change, and hidden in an unreadable folder, then the lists hold one deleted and one changed file, and the hidden one is not known.
+When the folder is away, or the drive goes away or is to be unplugged while files are compared, then no file that was not compared is listed as deleted.
+
+Tests: `CompareTests` (`DeletedAndChangedFilesAreToldFromTouchedAndHiddenOnes`, `WhatTheScanLeavesOutIsUnknown`, `NothingIsDeletedInAnOriginalThatIsAway`), `StoredTaskTests.Compare.cs`.
--- a/TC-2.md
+++ b/TC-2.md
@@ -8 +8,3 @@
 When an old version is opened and saved by another program, then the checkpoint is unchanged.
+
+Tests: `StoredTaskTests.AnOldVersionIsOpenedAsACopy`, `RestoreViewModelTests` (`ALongListStaysUsable`, `NamesAreSearched`, `AnOldVersionOpens`). The 5 seconds on Windows and saving from another program are looked at by hand.
```
