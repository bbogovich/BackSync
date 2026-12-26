---
id: TC-2
title: Order and circles
verifies: [C6, C7]
---

Given a backup into a folder, then a two-way sync or a checkpoint that would write to it is refused, and so is a backup into the folder of an earlier checkpoint; two checkpoints into one folder are accepted.
Given tasks of any kind that lead from A to B, then one that leads back to A is refused, also when only a folder in A or B is concerned; a chain that does not come back is accepted.
