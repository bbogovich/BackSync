---
id: TC-4
title: The answer, conflicts and what stays
verifies: [C9, C10, C11, C12, C13]
---

Given an answer for 2 files and a third file that appeared in the destination since, then the run asks again and nothing is changed.
Given a first run that is cut off, then the next run finishes it without removing anything that was not agreed.
Given a link, an online-only file, an unreadable folder or a left-out name on one side, then what has this path in the backup stays, with the folders above it.
Given a file in the original and a folder of the same name in the backup, and the reverse, then they change places; when the folder holds something that stays, it is reported as skipped.
Given a file that changes or becomes online-only between the scan and its copy, then it is skipped, and the next run copies it.
Given folders whose times differ, then their times are equal after the run.
