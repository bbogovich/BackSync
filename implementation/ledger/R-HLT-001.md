---
requirement: R-HLT-001
title: Status and lateness
status: implemented
version: 0.4.27
date: 2026-12-27
issue: 24
---

# R-HLT-001 — Status and lateness

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.27 | 2026-12-27 | implemented | #24 | C2 and C3: a repeated checkpoint is late a week after it was due (14, 38, 99 days) and has its own texts; one that keeps failing is told once | [Checkpoints](../narrative/architecture/checkpoints.md) |
| 0.4.26 | 2026-12-27 | implemented | #23 | C3: the link of a checkpoint saved on request has no reminder time and is never late | [Engine](../narrative/architecture/engine.md), [Checkpoints](../narrative/architecture/checkpoints.md) |
| 0.4.9 | 2026-12-26 | implemented | #9 | LinkHealth works out the status from stored facts and the clock; HomeViewModel does so at the start, every hour, after sleep and with each run, and tells once a day that the backup is late. The notification and the refresh after sleep are not checked on Windows yet. | [App](../narrative/architecture/app.md), [Engine](../narrative/architecture/engine.md), [Store](../narrative/architecture/store.md), [Not built yet, and checks still open](../narrative/open.md) |
