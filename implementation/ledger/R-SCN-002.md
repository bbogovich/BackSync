---
requirement: R-SCN-002
title: When to look again
status: implemented
version: 0.4.22
date: 2026-12-26
issue: 22
---

# R-SCN-002 — When to look again

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.22 | 2026-12-26 | implemented | #22 | The finder is connected: Scheduler runs the links it names. The watcher of Windows is still only compiled. | [Finding changes](../narrative/architecture/changes.md), [Running by itself](../narrative/architecture/running.md), [Not built yet, and checks still open](../narrative/open.md) |
| 0.4.22 | 2026-12-26 | partial | #21 | C1 to C12 and V1 in ChangeFinder, with the watcher of Windows behind IFolderNotices. Built and tested with made-up notices; the app connects it but does not start it until something runs the links it names (R-RUN-002). The watcher of Windows is only compiled. | [Finding changes](../narrative/architecture/changes.md), [Unplugging a drive](../narrative/architecture/unplugging.md), [Not built yet, and checks still open](../narrative/open.md) |
