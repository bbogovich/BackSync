---
id: TC-2
title: Moving to a new computer
verifies: [C4, C5, C6]
---

Given a drive from another computer, then its tasks appear paused; one whose folder is missing asks for it; and a backup with an empty original removes nothing.
Given a loaded backup whose original is empty or has other files, then its first run asks, and until the answer the drive is as it was.
Given a drive that is being let go, that is not recognised or that cannot be written, then no copy is written and nothing else stops.
Given a folder on the network in the copy, then it is not opened before "Load".
