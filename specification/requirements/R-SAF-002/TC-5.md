---
id: TC-5
title: Put back, interrupted or incomplete
verifies: [C7, C12, C13]
---

Given a "putBack" that ends before any of its changes, then each file is still complete on one side, the next run is held for the rest, and a second "putBack" finishes it.
Given a file that is in use, a drive that is full, a folder in the way or a file that changed since the question, then that file is left, the others are put back, and the user is told how many are missing and the name of one.
Given 19 files that a run of the last hour had removed, then the question says that "Put them back" does not undo that.
