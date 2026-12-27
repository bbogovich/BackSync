---
requirement: R-RUN-001
title: In the background
status: partial
version: 0.4.27
date: 2026-12-27
issue: 24
---

# R-RUN-001 — In the background

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.27 | 2026-12-27 | partial | #24 | C6: a checkpoint that is due by itself waits as a whole for mains power; C1 is not built and C5 not measured | [Running by itself](../narrative/architecture/running.md) |
| 0.4.24 | 2026-12-27 | partial | #35 | Audit, no change of code: no clause differs from 0.4.23. C1 is not built, C5 is not measured, and C6 is untested for a two-way sync (#44). | [Running by itself](../narrative/architecture/running.md), [Not built yet, and checks still open](../narrative/open.md) |
| 0.4.23 | 2026-12-26 | partial | #22 | C6 is built: an automatic run leaves large files for mains power while the battery is low, with a switch in the settings. Unit tested with made-up power; WindowsPower is only compiled. C5 has not been measured (TC-M1), and C1 is not built. | [Running by itself](../narrative/architecture/running.md), [App](../narrative/architecture/app.md), [Not built yet, and checks still open](../narrative/open.md) |
| 0.2.0 | 2026-12-26 | partial | #2 | C2, C3, C4 and C7 are built: the app lives with its icon, stops after a question, and runs once. Compiled only; TC-M1 has not been run on Windows. C1, C5 and C6 are not built. | [App](../narrative/architecture/app.md), [Not built yet, and checks still open](../narrative/open.md) |
