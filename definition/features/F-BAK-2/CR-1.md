---
id: F-BAK-2.CR-1
target: F-BAK-2
kind: revision
version: 0.3.0
date: 2026-12-25
issue: "#32"
summary: "SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32)"
from: c0bb57f524c7
to: 03366e724d8e
---

## Clauses

(none)

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -2,2 +2,2 @@
 
-**Change.** The same task feeds a drive that stays at home and one that lives elsewhere. Each has its own memory of where it was, so nobody has to track which drive has what. The off-site one may be a USB drive or a network drive that is brought home now and then.
+**Change.** The same task feeds a drive that stays at home and one that lives elsewhere. Each has its own memory of where it was, so nobody has to track which drive has what. The off-site one is a USB drive that is brought home now and then.
--- a/usecases/UC-2.md
+++ b/usecases/UC-2.md
@@ -7,3 +7,3 @@
 
-**Precondition:** the off-site drive was brought home or is reachable on the network.
+**Precondition:** the off-site drive was brought home.
 
```
