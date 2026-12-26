---
id: TC-3
title: What is there already
verifies: [C6, C7, C8, C9]
---

Given a new folder "a:b" with files, then none of them is copied, the rest is, and a second run neither copies nor removes anything of it, in a backup and in a two-way sync.
Given a file at the destination whose new version is too large, then the earlier version stays, also after a second run.
Given a folder that the destination spells in the other Unicode form, when a file in it changes and another is added, then both go into that folder.
Given both Unicode forms of a name in one folder, then neither is touched and both are reported.
