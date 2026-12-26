---
id: TC-1
title: Finding damage
verifies: [C1, C2, C3, C5, C8]
---

Given one changed byte, one missing file and one shared file in 3 checkpoints, then the first two are reported, and the shared one was read once.
Given a backed-up file without a stored fingerprint, then it is compared with the original and its fingerprint is stored.
"Copy them again" repairs the live backup and leaves the checkpoints alone.
