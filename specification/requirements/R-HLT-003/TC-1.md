---
id: TC-1
title: Finding damage
verifies: [C1, C2, C3, C5, C8]
---

Given one changed byte and one missing file in 3 checkpoints, then both are reported with the checkpoint they belong to, the progress reaches the full number of files, and the drive shows today as its last check.
Given a backed-up file without a stored fingerprint, then it is compared with the original and its fingerprint is stored.
"Copy them again" repairs the live backup and leaves the checkpoints alone.
