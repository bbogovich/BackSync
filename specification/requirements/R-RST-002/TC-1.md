---
id: TC-1
title: Back and undone
verifies: [C1, C2, C3]
---

Given a changed and a deleted file, when both are put back, then they equal the checkpoint and are not read-only, and the changed version is set aside, also with keepDays 0.
Given a damaged file in the checkpoint, then it is named.
