---
id: ADR-6
title: SQLite for the local store
status: active
version: 0.2.0
rev: 0
page: ARCH.3
slot: decisions
order: 150
hash: db0b5c06732c
---

D1: The local store is a SQLite database, used through Microsoft.Data.Sqlite, the only third-party runtime dependency
O1: rejected: JSON files — a baseline may hold hundreds of thousands of entries and must survive a power cut after every file
O2: rejected: an own file format — transactions and recovery are hard to get right
C1: The version is pinned in the project
