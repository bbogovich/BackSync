---
requirement: R-BAK-001
title: Planning a live backup
status: implemented
version: 0.4.18
date: 2026-12-26
issue: 18
---

# R-BAK-001 — Planning a live backup

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.18 | 2026-12-26 | implemented | #18 | C2: "Put them back" writes to the original when the user asks for it, and what it set aside there expires. A large change is held before anything else is done in the backup. | [Engine](../narrative/architecture/engine.md), [Not built yet, and checks still open](../narrative/open.md) |
| 0.4.8 | 2026-12-26 | implemented | #8 | Removals, the question before the first run into a folder that holds files, folders' times, and files and folders that change places are built and tested; the window is only compiled. | [Engine](../narrative/architecture/engine.md), [App](../narrative/architecture/app.md), [Not built yet, and checks still open](../narrative/open.md) |
| 0.2.0 | 2026-12-26 | partial | #6 | Replaced files are set aside now, and the baseline is written after each copy. C4 and C7 are still not built, nor the times of folders (C6). | [Engine](../narrative/architecture/engine.md), [Not built yet, and checks still open](../narrative/open.md) |
| 0.2.0 | 2026-12-26 | partial | #2 | C1, C2, C3, C5 and C8 are built and tested, C6 except the times of folders. C4 and C7 are not built, and a replaced file is not set aside yet. | [Engine](../narrative/architecture/engine.md), [Not built yet, and checks still open](../narrative/open.md) |
