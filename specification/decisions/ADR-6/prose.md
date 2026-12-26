**Context.** Dependencies are avoided unless the alternative is prohibitively expensive.

**Evaluation.** *Complexity:* crash-safe storage is genuinely hard. *Stability:* maintained by Microsoft as part of .NET; SQLite itself is among the most widely used libraries. *Own dependencies:* the four SQLitePCLRaw packages, of which one holds the SQLite library itself; nothing else on .NET 10. *Use:* a small part. *Licence:* MIT for Microsoft.Data.Sqlite, Apache-2.0 for SQLitePCLRaw, public domain for SQLite; confirmed in the packages (Microsoft.Data.Sqlite 10.0.16, SQLitePCLRaw 2.1.14) on 26 December 2026. No known vulnerability was reported for them on that day.

**Pinning.** The project names the exact version, and `packages.lock.json` pins the packages it brings along.
