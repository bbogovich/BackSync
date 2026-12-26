---
id: TC-4
title: Waiting and answers
verifies: [C9, C10, C11]
---

Given a run that is held for 30 of 100 files, when 25 of them are put back by hand, then the other 5 are still held, also after 2 hours and after a restart.
Given two drives and an original that was emptied, then each is held, also the one that comes back later; "proceed" for one empties that one alone, and the next large change is asked about again.
Given a backup of 100 files in which 30 were changed by hand, then they are restored without a question; given 30 files that only the backup has, then the run is held.
