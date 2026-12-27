---
requirement: R-SCN-001
title: Listing a folder
status: implemented
version: 0.4.33
date: 2026-12-27
issue: 30
---

# R-SCN-001 — Listing a folder

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.33 | 2026-12-27 | implemented | #30 | C3, C8, C10 and C11: the switch for temporary files and the user's own names, for all tasks; a change of the list makes nothing look deleted: a backup keeps its copies and its baseline, two folders are matched anew; not verified on Windows | [Settings and a new computer](../narrative/architecture/settings.md), [Engine](../narrative/architecture/engine.md), [Finding changes](../narrative/architecture/changes.md), [Not built yet, and checks still open](../narrative/open.md) |
| 0.4.5 | 2026-12-26 | implemented | #5 | C1 to C9: a folder lister below the scanner, the common patterns, online-only files, and links told apart from other reparse points. Tested on temporary folders with changed listings; the call to Windows is only compiled, and TC-M1 was not run. The settings for own names and the count of online-only files are not built. | [Engine](../narrative/architecture/engine.md), [App](../narrative/architecture/app.md), [Not built yet, and checks still open](../narrative/open.md) |
