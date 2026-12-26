---
id: TC-2
title: Lost notices
verifies: [C1, C3, C6]
---

Given a watcher that reports an overflow, then a full scan runs, and the watcher is running afterwards.
For a backup, the original has a watcher and the destination has none; for a "same" task both have one.
Each event in C3 leads to exactly one full scan per link.
