---
id: TC-1
title: Arrival with and without a notice
verifies: [C1, C2]
---

Given a known drive, when the fake layer sends an arrival notice, then the drive is present within 10 seconds of fake time.
When the notice is lost, then it is present after the next comparison, at most 30 seconds later.
