---
id: TC-2
title: Battery with two folders kept the same
verifies: [C6]
---

Given two folders kept the same, 15% on battery and an automatic run, then a 200 MB file new on one side waits and a 1 MB file is copied; a "both" answer where one version is 200 MB copies and renames nothing and the question stays with its answer. A run that nothing puts off carries both out.

Tests: `SyncRunTests.OnlyTheLargeCopyIsPutOff`, `FileQuestionTests.BothVersionsWaitWhileOneOfThemIsPutOff`, `SchedulerTests.OnlyLargeCopiesAndALowBatteryCount`.
