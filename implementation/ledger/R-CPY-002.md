---
requirement: R-CPY-002
title: Setting files aside
status: implemented
version: 0.4.17
date: 2026-12-26
issue: 20
---

# R-CPY-002 — Setting files aside

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.17 | 2026-12-26 | implemented | #20 | C4: the setup warns when 0 days is chosen; the code now covers C1 to C10. In a two-way sync, set-aside files on the side of the original expire too. The warning on screen is only compiled. | [Engine](../narrative/architecture/engine.md), [App](../narrative/architecture/app.md), [Not built yet, and checks still open](../narrative/open.md) |
| 0.4.17 | 2026-12-26 | partial | #17 | C10: what a first match replaces stays at least 30 days, whatever the task keeps. Still without the warning of C4, and no screen lists or brings back files yet. | [Engine](../narrative/architecture/engine.md), [Not built yet, and checks still open](../narrative/open.md) |
| 0.4.6 | 2026-12-26 | partial | #6 | C1 to C3 and C5 to C9: the set-aside store with its records, daily expiry, bringing back, and the offer to make room. C4 without its warning, because nothing in the app can choose 0 days yet. No screen lists or brings back files yet (R-RST-002). | [Engine](../narrative/architecture/engine.md), [App](../narrative/architecture/app.md), [Not built yet, and checks still open](../narrative/open.md) |
