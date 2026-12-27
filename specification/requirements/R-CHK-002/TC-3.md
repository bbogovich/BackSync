---
id: TC-3
title: Low battery, a pause and changed files
verifies: [C6, C7]
---

Given a battery below 20% and a file of more than 100 MB, when a checkpoint is due, then nothing is written and no run is stored; it is saved after the laptop is plugged in. With small files only it is saved at once, and a request never waits.
Given a pause of the task or of everything, then nothing starts until it ends, and one checkpoint is saved then.
Given a repeating task that is not due, when a file changes, then nothing starts.
