---
id: TC-2
title: Limits
verifies: [C2, C3, C5]
---

Given a FAT32 drive and a file of 5 GB, then the task cannot be created and the file is named.
Given a file that grows to 5 GB later, then it is skipped with its reason.
Given an exFAT drive and the same file, then the task is created without a warning.
