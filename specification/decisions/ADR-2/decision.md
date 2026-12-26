---
id: ADR-2
title: An own engine instead of wrapping Robocopy
status: active
version: 0.2.0
rev: 0
page: ARCH.3
slot: decisions
order: 110
hash: 7bdbfcd6410f
---

D1: BackSync copies files with its own engine
O1: rejected: calling Robocopy — it is one-way, cannot say why a file was skipped in a form the app can rely on, and removes files without setting them aside
O2: rejected: bundling rsync — it needs a Unix layer on Windows, and is GPL
O3: rejected: building on FreeFileSync — its licence terms and separate process do not fit, and its two-way database is not accessible *(licence not verified)*
C1: The engine must be tested thoroughly, because it deletes files
