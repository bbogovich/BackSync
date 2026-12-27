---
requirement: R-CHK-002
title: Repeating checkpoints
status: implemented
version: 0.4.27
date: 2026-12-27
issue: 24
---

# R-CHK-002 — Repeating checkpoints

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.27 | 2026-12-27 | implemented | #24 | C1 to C7 and V1: CheckpointSchedule works out when one is due from the last runs in the store, and Scheduler.Checkpoints looks at the start, every hour, when a place comes back and after each run; a day after a failure, an hour after one cut off; put off as a whole on low battery; not verified on Windows | [Checkpoints](../narrative/architecture/checkpoints.md), [Running by itself](../narrative/architecture/running.md) |
