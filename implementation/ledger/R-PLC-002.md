---
requirement: R-PLC-002
title: Recognising a drive
status: implemented
version: 0.4.10
date: 2026-12-26
issue: 10
---

# R-PLC-002 — Recognising a drive

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.10 | 2026-12-26 | implemented | #10 | C1 to C17: drives are recognised by marker and serial numbers, BackSync asks when that is not certain, a replacement takes over the places, and places stored with a letter are given their drive. Tested on made-up partitions in all six orders, with and without hardware serial numbers; the calls to Windows, the dialog and the tool are only compiled, and no real drive was used. No screen lets a drive be chosen yet. | [Drives](../narrative/architecture/drives.md), [Places](../narrative/architecture/places.md), [Store](../narrative/architecture/store.md), [App](../narrative/architecture/app.md), [Not built yet, and checks still open](../narrative/open.md) |
