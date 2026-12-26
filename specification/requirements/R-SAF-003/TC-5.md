---
id: TC-5
title: A refused destination stays as it was
verifies: [C1, C2, C5, C8]
---

Given a stored backup, when a destination is added that is inside its original or another destination, or is a whole drive, then it is refused, has no marker, and the task is unchanged.
