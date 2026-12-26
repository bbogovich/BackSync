---
id: TC-1
title: Replace, remove, bring back
verifies: [C1, C2, C6, C7, C8]
---

Given a replaced and a removed file, then both are listed with time, task and reason; when both are brought back, then the old contents are at their old paths and the version in between is set aside.
Given keepDays 0, when a file is brought back, then the present one is still set aside.
Given a rename that fails, then the earlier version is back at its path.
Given a record with a path that leads out of its folder, then it is not listed.
