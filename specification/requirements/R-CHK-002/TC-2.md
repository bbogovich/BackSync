---
id: TC-2
title: The time that is counted, and a failure
verifies: [C2, C5]
---

Given a weekly task whose last checkpoint bears 20:15 before the clocks change, then the next is due at 20:15 a week later; a time that the change leaves out moves an hour later.
Given a last checkpoint that bears a date two days ahead, then one is due now.
Given a checkpoint that failed, then nothing starts for a day, also after a restart and when the drive comes and goes; given one that was cut off, for an hour. A request saves one at once.
