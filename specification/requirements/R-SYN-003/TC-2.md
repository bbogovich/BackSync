---
id: TC-2
title: Changes during a run
verifies: [C1]
---

Given a file that is edited between scan and copy, then it is not touched in this run and is handled in the next.
Given a file that becomes online-only between scan and copy, then it is not read.
