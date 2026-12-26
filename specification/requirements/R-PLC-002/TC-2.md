---
id: TC-2
title: Letters, names and twins
verifies: [C5, C7]
---

Given two known drives whose letters are exchanged and whose partition names are both BACKUP, then each is recognised as itself.
Given two connected drives with the same driveId, then neither is present and one question is open.
Given three known exFAT drives attached in each of the six possible orders, with letters given out in order of attachment, then every drive is recognised as itself and each task writes to the drive it was set up with.
