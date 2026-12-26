---
id: TC-1
title: Two checkpoints
verifies: [C1, C2, C4, C5]
---

Given 100 files and a checkpoint, when 3 are changed and a second one is saved, then both folders hold 100 files each, 100 files were written for the second one, all are read-only, and each list holds 100 fingerprints.
