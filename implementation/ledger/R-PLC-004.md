---
requirement: R-PLC-004
title: Unplugging safely
status: implemented
version: 0.4.22
date: 2026-12-26
issue: 21
---

# R-PLC-004 — Unplugging safely

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.22 | 2026-12-26 | implemented | #21 | C9: a watched folder of an automatic task counts as work on its drive; the watch closes before Windows is asked or answered. | [Unplugging a drive](../narrative/architecture/unplugging.md), [Finding changes](../narrative/architecture/changes.md), [Not built yet, and checks still open](../narrative/open.md) |
| 0.4.12 | 2026-12-26 | implemented | #12 | C1 to C10: Unplug in the window and the menu ends the work on the drive, closes everything on it and asks Windows to eject it; it can be unplugged only after Windows confirms; Safely remove of Windows is answered within 5 seconds; a released drive is left alone until it arrives again. Tested with a made-up Windows and clock; the calls to Windows, the menu, the notification and the button are only compiled, and TC-M1 (C4, V1) has not been run. | [Unplugging a drive](../narrative/architecture/unplugging.md), [Arrivals and departures](../narrative/architecture/watching.md), [App](../narrative/architecture/app.md), [Engine](../narrative/architecture/engine.md), [Not built yet, and checks still open](../narrative/open.md) |
