---
id: TC-2
title: An unreachable NAS
verifies: [C3, C4, C9]
---

Given a probe that fails, then no file access is attempted and the place is away.
Given a file access that never returns, then the place is away after 20 seconds and other tasks go on.
Given a NAS that is present and answers the probe, when 30 seconds pass, then its folder is not opened again.
