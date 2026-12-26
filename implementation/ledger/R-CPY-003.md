---
requirement: R-CPY-003
title: Names, sizes and formats
status: partial
version: 0.4.14
date: 2026-12-26
issue: 14
---

# R-CPY-003 — Names, sizes and formats

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.14 | 2026-12-26 | partial | #14 | C1, C2, C4 to C11: names are judged by the rules of Windows and compared in Unicode form C, a drive with FAT or FAT32 gets no file of 4 GB or more, and what is skipped is never taken for deleted. C3: the refusal and the largest file are there, but no window shows them and the app cannot add a destination yet. Tested with made-up places and formats; the question to Windows for the format is only compiled. | [Engine](../narrative/architecture/engine.md), [Store](../narrative/architecture/store.md), [App](../narrative/architecture/app.md), [Not built yet, and checks still open](../narrative/open.md) |
