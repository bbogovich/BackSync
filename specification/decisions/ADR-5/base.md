---
id: ADR-5
title: Checkpoints as ordinary folders with hard links
status: active
version: 0.2.0
rev: 0
page: ARCH.3
slot: decisions
order: 140
hash: 289d1e37df96
---

D1: A checkpoint is a dated folder of real files; on NTFS, unchanged files are hard links to the previous checkpoint
O1: rejected: an archive or block store — smaller, but unreadable without BackSync
O2: rejected: only the changed files — no checkpoint would be complete by itself
O3: rejected: Windows shadow copies — tied to one disk and need administrator rights
C1: Formats without hard links need full copies, which setup announces
C2: Editing a file in one checkpoint would change it in others, so files are marked read-only
C3: Windows allows 1023 further links to a file; the engine makes a fresh copy before that
<!-- file: prose.md -->
**Context.** The user must be able to rely on the files even when the app is gone.

**Decision.** The method of `rsync --link-dest`. The link limit is from [CreateHardLink](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-createhardlinkw) (checked 2026-12-25).

**Consequences.** A damaged stored file is damaged in every checkpoint that shares it; checking a drive finds this.
