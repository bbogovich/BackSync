---
id: TC-2
title: Showing and opening
verifies: [C4, C5, C6]
---

Given a list with 50,000 files, then the first rows appear within 5 seconds, and typing part of a name filters them.
When an old version is opened and saved by another program, then the checkpoint is unchanged.

Tests: `StoredTaskTests.AnOldVersionIsOpenedAsACopy`, `RestoreViewModelTests` (`ALongListStaysUsable`, `NamesAreSearched`, `AnOldVersionOpens`). The 5 seconds on Windows and saving from another program are looked at by hand.
