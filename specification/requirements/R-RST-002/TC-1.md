---
id: TC-1
title: Back and undone
verifies: [C1, C2, C3, C8, C11, V1]
---

Given a changed and a deleted file, when both are put back, then they equal the checkpoint and are not read-only, and the changed version is set aside, also with keepDays 0.
Given a damaged file in the checkpoint, then it is named, it is put nowhere, and the present file is unchanged.
Given a present file that is in use, or changed after the comparison, then the first is left and named, and the second is set aside as it is now.
Given a restore of changed and deleted files, when it is undone, then the folder is as it was, without the files and folders the restore made.
