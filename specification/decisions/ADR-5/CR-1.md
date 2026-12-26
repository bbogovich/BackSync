---
id: ADR-5.CR-1
target: ADR-5
kind: revision
version: 0.3.0
date: 2026-12-25
issue: "#32"
summary: "SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32)"
from: 289d1e37df96
to: 83487bd175df
---

## Clauses

@ meta.title
- Checkpoints as ordinary folders with hard links
+ Checkpoints as complete ordinary folders
@ D1 edit
~ A checkpoint is a dated folder [-of-]{+with a+} real [-files;-]{+copy+} [-on-]{+of+} [-NTFS,-]{+every+} [-unchanged files are hard links to the previous checkpoint-]{+file+}
@ O4 insert after O3
+ rejected: hard links to unchanged files, the method of `rsync --link-dest` — exFAT has none, and for a couple of GB they save nothing worth the risk of one damaged file in every checkpoint
@ C1 edit
~ [-Formats-]{+Each+} [-without-]{+checkpoint+} [-hard-]{+needs+} [-links need-]{+the+} full [-copies,-]{+space,+} which setup [-announces-]{+says+}
@ C2 edit
~ [-Editing-]{+Damage+} [-a file in-]{+to+} one checkpoint [-would-]{+cannot+} [-change-]{+reach+} [-it in others, so-]{+another;+} files are marked read-only{+ against edits by accident+}
@ C3 delete
- Windows allows 1023 further links to a file; the engine makes a fresh copy before that

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -1,5 +1,5 @@
-**Context.** The user must be able to rely on the files even when the app is gone.
+**Context.** The user must be able to rely on the files even when the app is gone. The drives are exFAT and the folders hold a couple of GB (SRC-2).
 
-**Decision.** The method of `rsync --link-dest`. The link limit is from [CreateHardLink](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-createhardlinkw) (checked 2026-12-25).
+**Decision.** Full copies. Hard links are an [NTFS feature](https://learn.microsoft.com/en-us/windows/win32/fileio/hard-links-and-junctions) (checked 2026-12-25), so they would not work on these drives.
 
-**Consequences.** A damaged stored file is damaged in every checkpoint that shares it; checking a drive finds this.
+**Consequences.** Twelve monthly checkpoints of 2 GB take 24 GB. If much larger folders are ever frozen, this decision needs another look.
```
