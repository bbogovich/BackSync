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
<!-- file: prose.md -->
**Context.** Dependencies are avoided unless the alternative is prohibitively expensive.

**Evaluation.** *Complexity:* crash-safe storage is genuinely hard. *Stability:* maintained by Microsoft as part of .NET; SQLite itself is among the most widely used libraries. *Own dependencies:* SQLitePCLRaw and the SQLite library. *Use:* a small part. *Licence:* MIT for the package, public domain for SQLite; to be confirmed for SQLitePCLRaw when the package is added.
