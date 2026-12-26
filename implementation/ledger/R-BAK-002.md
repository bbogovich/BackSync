---
requirement: R-BAK-002
title: Several destinations
status: implemented
version: 0.4.18
date: 2026-12-26
issue: 18
---

# R-BAK-002 — Several destinations

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.18 | 2026-12-26 | implemented | #18 | An emptied original is held for each destination, also for one that comes back later, and the answer for one does not count for another. | [Engine](../narrative/architecture/engine.md), [App](../narrative/architecture/app.md), [Not built yet, and checks still open](../narrative/open.md) |
| 0.4.13 | 2026-12-26 | implemented | #13 | C1 to C8: each destination is a link with its own baseline, dates, reminder and first run; a run goes through them one after the other, and an error, a missing drive or an unplugged one ends only its own; Home has a line for each. Tested with the real store and engine, where folders stand for the drives. The app cannot add a second destination yet, the window is only compiled, and no real drive was used. | [Engine](../narrative/architecture/engine.md), [App](../narrative/architecture/app.md), [Not built yet, and checks still open](../narrative/open.md) |
