---
id: ADR-6.CR-1
target: ADR-6
kind: correction
version: 0.4.3
date: 2026-12-26
issue: "#3"
summary: "as built (#3): licences confirmed; Home shows the last success and the states of a damaged or unusable store"
from: db0b5c06732c
to: 69c5d5a51938
---

## Clauses

(none)

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -2,2 +2,4 @@
 
-**Evaluation.** *Complexity:* crash-safe storage is genuinely hard. *Stability:* maintained by Microsoft as part of .NET; SQLite itself is among the most widely used libraries. *Own dependencies:* SQLitePCLRaw and the SQLite library. *Use:* a small part. *Licence:* MIT for the package, public domain for SQLite; to be confirmed for SQLitePCLRaw when the package is added.
+**Evaluation.** *Complexity:* crash-safe storage is genuinely hard. *Stability:* maintained by Microsoft as part of .NET; SQLite itself is among the most widely used libraries. *Own dependencies:* the four SQLitePCLRaw packages, of which one holds the SQLite library itself; nothing else on .NET 10. *Use:* a small part. *Licence:* MIT for Microsoft.Data.Sqlite, Apache-2.0 for SQLitePCLRaw, public domain for SQLite; confirmed in the packages (Microsoft.Data.Sqlite 10.0.16, SQLitePCLRaw 2.1.14) on 26 December 2026. No known vulnerability was reported for them on that day.
+
+**Pinning.** The project names the exact version, and `packages.lock.json` pins the packages it brings along.
```
