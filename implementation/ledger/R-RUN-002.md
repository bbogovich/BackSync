---
requirement: R-RUN-002
title: What runs and when
status: implemented
version: 0.4.35
date: 2026-12-27
issue: 45
---

# R-RUN-002 — What runs and when

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.35 | 2026-12-27 | implemented | #45 | C10: the rest of a run for files in use, in a task on request, is kept in Scheduler while a place is away and runs once when it is back; before, it was lost. Unit tested with a made-up clock and made-up places; not checked on Windows. It is not stored, so closing BackSync loses it. | [Running by itself](../narrative/architecture/running.md), [Not built yet, and checks still open](../narrative/open.md) |
| 0.4.23 | 2026-12-26 | implemented | #22 | C1 to C12 and V1 in Scheduler, with the pause stored, the page of a task, and Heartbeat for the progress. Unit tested with a made-up clock and made-up places; the windows, the menu of the icon and WindowsPower are only compiled. | [Running by itself](../narrative/architecture/running.md), [App](../narrative/architecture/app.md), [Store](../narrative/architecture/store.md), [Not built yet, and checks still open](../narrative/open.md) |
