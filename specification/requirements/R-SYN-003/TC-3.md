---
id: TC-3
title: One bad file, and stopping
verifies: [C3, C4]
---

Given 10 files of which the 4th cannot be read, then 9 are copied and one is skipped with its reason.
Given a stop during a 2 GB copy, then the run ends within 2 seconds, and no partial file is left under any name.
