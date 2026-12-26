---
requirement: R-PLC-003
title: Noticing arrivals and departures
status: implemented
version: 0.4.11
date: 2026-12-26
issue: 11
---

# R-PLC-003 — Noticing arrivals and departures

<!-- written by `vio-docs ledger record`; never edit -->

| Version | Date | Status | Issue | Change in the code | Pages |
|---|---|---|---|---|---|
| 0.4.11 | 2026-12-26 | implemented | #11 | C1 to C11: drives and network places are noticed by the notices of Windows and a look every 30 seconds; locked, refused, blocked and unsure are told apart; a run that loses a place stops without recording a deletion; the window Drives and places shows them. Tested with a made-up Windows layer and clock; the notices, the lock, the error numbers of a real NAS, the sign-in dialog and the window are only compiled, and V1 has not been tried with a real cable. | [Arrivals and departures](../narrative/architecture/watching.md), [App](../narrative/architecture/app.md), [Places](../narrative/architecture/places.md), [Drives](../narrative/architecture/drives.md), [Not built yet, and checks still open](../narrative/open.md) |
