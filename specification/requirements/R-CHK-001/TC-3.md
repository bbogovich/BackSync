---
id: TC-3
title: Interruption and room
verifies: [C6, C7, C9]
---

Given a drive removed after 40 of 100 files, then the checkpoint is not offered for restoring, and is complete or gone after the drive returns.
Given a file in use, then the checkpoint finishes and names it as skipped.
Given too little room, then nothing is written.
