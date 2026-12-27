---
requirement: R-CHK-001
title: Saving a checkpoint
status: implemented
version: 0.4.26
date: 2026-12-27
issue: 23
---

# R-CHK-001 — Saving a checkpoint

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.26 | 2026-12-27 | implemented | #23 | C1 to C9 and V1: SyncEngine.RunCheckpoint copies every file into a dated folder with its list beside it, finished last; unfinished ones of the task are removed at the next run, when a place comes or goes and every hour; finished ones only by the user on the page of the task; not verified on Windows | [Checkpoints](../narrative/architecture/checkpoints.md) |
