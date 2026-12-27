---
requirement: R-CPY-001
title: Copying a file safely
status: implemented
version: 0.4.26
date: 2026-12-27
issue: 23
---

# R-CPY-001 — Copying a file safely

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.26 | 2026-12-27 | implemented | #23 | C4: files in use are not tried again for a checkpoint | [Engine](../narrative/architecture/engine.md), [Checkpoints](../narrative/architecture/checkpoints.md) |
| 0.4.6 | 2026-12-26 | implemented | #6 | C1 to C9: copies under a temporary name with fingerprint, length, time and flush, three tries for files in use, leftovers deleted in the backup, and the room checked before a run and each file. Tested on macOS with a destination that fails after any number of bytes; Windows' refusal of files in use and its answer about free room are only compiled. | [Engine](../narrative/architecture/engine.md), [App](../narrative/architecture/app.md), [Store](../narrative/architecture/store.md), [Not built yet, and checks still open](../narrative/open.md) |
