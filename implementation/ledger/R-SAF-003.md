---
requirement: R-SAF-003
title: Folder pairs that cannot work
status: implemented
version: 0.4.15
date: 2026-12-26
issue: 20
---

# R-SAF-003 — Folder pairs that cannot work

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.15 | 2026-12-26 | implemented | #20 | The setup checks the folders while they are chosen and again at Start, and shows the reason. Tested with made-up places; no real drive, NAS or link was tried. | [Places](../narrative/architecture/places.md), [App](../narrative/architecture/app.md), [Not built yet, and checks still open](../narrative/open.md) |
| 0.4.15 | 2026-12-26 | partial | #15 | C1 to C8: folders are compared by marker, by drive and by network address, and a task or a further destination that cannot work is refused with the reason, the other task or a folder to take instead, before anything is written. The app cannot reach it yet: nothing chooses a folder, and no window shows the reason. Tested with made-up places; no real drive, NAS or link was tried. | [Places](../narrative/architecture/places.md), [Engine](../narrative/architecture/engine.md), [Not built yet, and checks still open](../narrative/open.md) |
