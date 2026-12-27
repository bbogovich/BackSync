---
requirement: R-HLT-003
title: Checking a drive
status: implemented
version: 0.4.31
date: 2026-12-27
issue: 28
---

# R-HLT-003 — Checking a drive

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.31 | 2026-12-27 | implemented | #28 | Reads every file of the one-way backups and checkpoints on a drive and compares its SHA-256; tells damage from changes and from a drive that is gone; stops, goes on after a restart and gives way to runs; Copy them again; a reminder after 6 months; not verified on Windows | [Checking a drive](../narrative/architecture/checking.md) |
