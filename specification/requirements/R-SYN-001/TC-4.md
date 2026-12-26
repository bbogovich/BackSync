---
id: TC-4
title: Folders, kinds and case
verifies: [C7, C8, C9]
---

Given a folder deleted on one side in which the other side has a new file, then the folder and the new file stay and the rest is removed.
Given a folder deleted on one side in which the other side has a file in question, a link or a Thumbs.db, then the folder stays.
Given a file replaced by a folder of the same name, then there is a question.
Given Notes.txt and notes.txt on a side that allows both, then both are reported as skipped and nothing is changed; the same for two folders, whatever is in them.
