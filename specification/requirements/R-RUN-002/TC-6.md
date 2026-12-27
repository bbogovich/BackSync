---
id: TC-6
title: Removing a task
verifies: [C12]
---

Given a task that has run, when it is removed, then the files, the markers and the set-aside files on both sides are as before, nothing watches its folders and it never runs again.
Given another task that is running on the same drive, then removing does not wait for it.
Tests: `RemovingATaskLeavesTheFiles`, `RemovingATaskDoesNotWaitForAnotherOnTheSameDrive` in `SchedulerTests`.
