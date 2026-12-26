---
id: TC-1
title: Failure at any point
verifies: [C1, C2, C6]
---

Given a destination that fails after n bytes, for several n, then the earlier version is still in place under the real name, and after the next run no `.backsync-part` file is left.
