**Context.** The user must be able to rely on the files even when the app is gone. The drives are exFAT and the folders hold a couple of GB (SRC-2).

**Decision.** Full copies. Hard links are an [NTFS feature](https://learn.microsoft.com/en-us/windows/win32/fileio/hard-links-and-junctions) (checked 2026-12-25), so they would not work on these drives.

**Consequences.** Twelve monthly checkpoints of 2 GB take 24 GB. If much larger folders are ever frozen, this decision needs another look.
