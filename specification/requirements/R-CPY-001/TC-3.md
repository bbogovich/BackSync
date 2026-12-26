---
id: TC-3
title: Files in use, and room
verifies: [C4, C5, C7, C8, C9]
---

Given a file open for writing, then it is skipped with "in use" and tried again at the stated times.
Given a drive with too little room, then the run does not start and names the missing amount.
Given room that runs out during a run, then the files that no longer fit are skipped with "no room", and those copied before are complete.
