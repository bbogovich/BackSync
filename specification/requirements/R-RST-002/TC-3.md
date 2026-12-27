---
id: TC-3
title: Passing it on
verifies: [C7]
---

Given a folder that is kept the same as another, when a deleted file is put back, then the next run copies it to the other side and does not remove it.
Given a folder with a backup, when a file is put back that has the size and time of the last run, then the next run copies it.
Given so many replaced files that a task will ask before it carries them on, then the restore says so and stays, and the task asks.
