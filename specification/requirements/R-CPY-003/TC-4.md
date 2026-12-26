---
id: TC-4
title: Setup without an answer
verifies: [C10, C11]
---

Given a drive whose format Windows does not say and a file of 5 GB, then the destination is accepted.
Given a FAT32 drive and a file of 5 GB, then the drive is refused and no marker is on it.
