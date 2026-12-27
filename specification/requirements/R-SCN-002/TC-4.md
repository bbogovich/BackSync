---
id: TC-4
title: No needless runs, and no missed ones
verifies: [C7, C8, C9, C10, C11, C12]
---

Given a file that never rests and another that does, then a run starts 30 seconds after the other has come to rest.
Given a run that copies in both directions, then the notices about its own copies, about `.backsync` and about left-out names lead to no run.
Given a watcher that is lost each time as soon as it starts, or a run that always ends with an error, then the pause before the next one grows by a minute, up to 15.
Given a folder that cannot be watched, or a drive whose removal is not announced, then it has no watcher and its changes arrive with the next full scan.
Given a task that is paused, then it has no watcher, and it gets a full scan when the pause ends.
Given a run that the user stopped, then nothing starts before the next regular full scan.

Automated, like TC-1 to TC-3, in `tests/BackSync.Core.Tests/ChangeFinderTests.cs`, with made-up notices, drives and clock.
