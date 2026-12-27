---
id: TC-4
title: Questions hold for runs nobody started
verifies: [C9]
---

Given a backup whose first match waits for an answer, when a day passes and its places come and go, then it does not run until the user answers or starts it.
Given a backup held for a large change, then the finder's regular scans run it again, each run is held, and no file is removed.
Given files removed a few at a time over several automatic runs of one hour, then the run in which they pass the limit is held; the same number spread over many hours is not.
Given a file with two versions, then automatic runs leave both as they are and keep the one question.
Tests: `AFirstMatchWaitsForTheUser`, `ALargeChangeStaysHeld`, `ASlowDeletionIsAddedUpOverAutomaticRuns`, `ADeletionOverManyHoursIsNotAskedAbout`, `AnOpenQuestionIsNotAnsweredByARun` in `SchedulerTests`.
