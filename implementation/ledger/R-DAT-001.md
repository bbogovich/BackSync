---
requirement: R-DAT-001
title: What is stored, and where
status: implemented
version: 0.4.33
date: 2026-12-27
issue: 30
---

# R-DAT-001 — What is stored, and where

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.33 | 2026-12-27 | implemented | #30 | C4 to C6 and C9 to C13: a copy of tasks, places and settings on each backup drive, one file for each computer, whole or not at all; loading it checked completely, with tasks paused, identities of their own and no baseline; the report without names. C7: no network code, TC-M1 not run; not verified on Windows | [Settings and a new computer](../narrative/architecture/settings.md), [Store](../narrative/architecture/store.md), [Putting files back](../narrative/architecture/restore.md), [Not built yet, and checks still open](../narrative/open.md) |
| 0.2.0 | 2026-12-26 | partial | #3 | C1, C2, C3 and C8: a SQLite database behind IStore, with versions of its layout, damage set aside and a log. Not built: C4, C5, C6 (once drives are known). C7: no network code, TC-M1 not run. | [Store](../narrative/architecture/store.md), [App](../narrative/architecture/app.md), [Not built yet, and checks still open](../narrative/open.md) |
