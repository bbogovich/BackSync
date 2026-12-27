---
requirement: R-SAF-001
title: Two versions of a file
status: implemented
version: 0.4.25
date: 2026-12-27
issue: 43
---

# R-SAF-001 — Two versions of a file

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.25 | 2026-12-27 | implemented | #43 | C4: what an answer sets aside now stays 30 days at least also in a task that keeps fewer, and the dialog says so. The dialog on screen is only compiled. | [Engine](../narrative/architecture/engine.md), [App](../narrative/architecture/app.md) |
| 0.4.20 | 2026-12-26 | implemented | #19 | Questions about files are stored, shown in their dialog and answered, and an answer is carried out only for the versions shown (C1 to C10). Only a two-way sync raises them, and the app has no such task yet, so the dialog cannot be reached. It is only compiled; its model and the engine are tested, nothing was tried on Windows. | [Engine](../narrative/architecture/engine.md), [App](../narrative/architecture/app.md), [Store](../narrative/architecture/store.md), [Not built yet, and checks still open](../narrative/open.md) |
