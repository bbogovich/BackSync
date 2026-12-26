---
id: TC-1
title: Arrival with and without a notice
verifies: [C1, C2, C10, C11]
---

Given a known drive, when the fake layer sends an arrival notice, then the drive is present within 10 seconds of fake time.
When the notice is lost, then it is present after the next comparison, at most 30 seconds later.
When the partition is not ready at the notice, then it is present 3 seconds later.
When the drive is removed, then the place is away, and the time it was last seen is kept.
