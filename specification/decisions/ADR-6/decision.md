---
id: ADR-6
title: SQLite for the local store
status: active
version: 0.4.3
rev: 1
page: ARCH.3
slot: decisions
order: 150
hash: 69c5d5a51938
---

D1: The local store is a SQLite database, used through Microsoft.Data.Sqlite, the only third-party runtime dependency
O1: rejected: JSON files — a baseline may hold hundreds of thousands of entries and must survive a power cut after every file
O2: rejected: an own file format — transactions and recovery are hard to get right
C1: The version is pinned in the project
