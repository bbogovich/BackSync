---
id: TC-7
title: The rest of a run while a place is away
verifies: [C1, C6, C10, C11]
---

Given a link on request that is to run again for files that were in use, and its place is away as that falls due, then nothing runs, and nothing is looked for all the time, also not for days; when the place is back, then it runs once, after the 2 seconds of C11 and within 10 seconds.
Given a place that comes and goes, then the link runs once, and not before the place stays for 2 seconds.
Given a pause as well, then it runs once, after the pause has ended and the place is back, in either order.
Given a run that finds the place away before anybody noticed, or a drive that Windows did not let go after all, then the link still runs once; on a drive that was let go it runs only when the drive has come back.
Given a link on request with nothing left to do again, a run by the user meanwhile, or a removed task, then nothing runs by itself when the place is back.
Given an automatic link, or a task that became automatic meanwhile, then it runs once, not twice.
Tests: `SchedulerTests.Retries.cs`.
