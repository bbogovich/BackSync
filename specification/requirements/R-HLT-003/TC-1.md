---
id: TC-1
title: Finding damage
verifies: [C1, C2, C3, C5, C8, C9, C10, C12, C14]
---

Given one changed byte and one missing file in 3 checkpoints, then both are reported with the checkpoint they belong to, the progress reaches the full number of files, and the drive shows today as its last check.
Given a backed-up file without a stored fingerprint, then it is compared with the original and its fingerprint is stored.
Given a copy that the user changed, one that the task has not updated yet, an extra file and a drive that is pulled out, then none is named as damaged.
Given an original that was changed, is gone or is damaged itself, then "Copy them again" leaves the copy as it is and says why.
"Copy them again" repairs the live backup and leaves the checkpoints alone.
