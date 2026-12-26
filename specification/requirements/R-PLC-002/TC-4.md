---
id: TC-4
title: Replacements, refusals and places with a letter
verifies: [C12, C13, C14, C15, C16, C17]
---

Given a drive that was answered with "something else", when it is looked at again, then there is no question; when one of its serial numbers changes, then there is one.
When the answer is "a replacement", then the backup is on the new drive under a new driveId, the next run makes a complete copy, and an original on the old drive is away.
Given a folder on the new drive that carries another place's marker, when the answer is "a replacement", then it is refused and nothing changes.
Given the known drive itself is connected, then "the known drive" and "a replacement" are refused.
Given a write-protected drive without a hardware serial number, when it is set up, then it is refused; with one, it is accepted.
Given a place stored with a letter, when its drive is connected under any letter, then the place is stored with that drive; when two drives carry the place's marker, then it is away.
