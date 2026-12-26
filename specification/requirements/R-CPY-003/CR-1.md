---
id: R-CPY-003.CR-1
target: R-CPY-003
kind: revision
version: 0.3.0
date: 2026-12-25
issue: "#32"
summary: "SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32)"
from: d560c5def91a
to: 079474f709e7
---

## Clauses

@ C2 edit
~ A-COPY-1 MUST find out at setup whether a destination supports files of 4 GB [-and-]{+or+} [-hard links,-]{+more,+} by the format for a drive and by [-a-]{+asking+} [-trial in `.backsync`-]{+Windows+} for a network [-place.-]{+place, and MUST accept NTFS and exFAT without a warning.+}

## Files

```diff
--- a/TC-2.md
+++ b/TC-2.md
@@ -8,2 +8,2 @@
 Given a file that grows to 5 GB later, then it is skipped with its reason.
-Given a network place where the trial link fails, then hard links are recorded as not supported.
+Given an exFAT drive and the same file, then the task is created without a warning.
```
