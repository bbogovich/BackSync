---
id: TC-1
title: Deleted, changed and the same
verifies: [C1, C2, C3]
---

Given one file each that was deleted, changed, touched without a change, and hidden in an unreadable folder, then the lists hold one deleted and one changed file, and the hidden one is not known.
When the folder is away, or the drive goes away or is to be unplugged while files are compared, then no file that was not compared is listed as deleted.

Tests: `CompareTests` (`DeletedAndChangedFilesAreToldFromTouchedAndHiddenOnes`, `WhatTheScanLeavesOutIsUnknown`, `NothingIsDeletedInAnOriginalThatIsAway`), `StoredTaskTests.Compare.cs`.
