---
id: TC-5
title: What cannot run holds up nothing
verifies: [C10, C11]
---

Given a drive that was released to be unplugged, then no automatic run starts on it until it has come back.
Given a run that cannot start, then it is tried again after 10 seconds, and the other links run meanwhile.
Given a "same" link and a backup whose places arrive a moment apart, then the "same" link runs first.
Tests: `ADriveThatIsLetGoIsLeftAlone`, `ARunThatCannotStartHoldsUpNothing`, `ABackupWaitsForWhatIsKeptTheSame` in `SchedulerTests`.
