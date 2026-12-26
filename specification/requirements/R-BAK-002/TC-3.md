---
id: TC-3
title: Each drive for itself
verifies: [C2, C6, C7, C8]
---

Given two connected drives, when the run to the first fails or that drive is unplugged, then the second is still updated; when the user stops the run, then the second is not started.
Given two drives that both hold a file the original lacks, when the question is answered for one, then only that one is updated and the other asks again.
Given a task with two drives, when its original or one of its destinations is added again, then it is refused and the task stays as it was.
