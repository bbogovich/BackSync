---
title: "Requirements: Finding changes"
spec_version: 0.2.0
status: draft
updated: 2026-12-25
page_id: REQ.SCN
---

# Requirements: Finding changes

### R-SCN-001 — Listing a folder

**Requires:** R-PLC-001

**Requirement.** A scan is a list of names, sizes and times. What it could not see it says so, and nothing is concluded from it.

**Rationale.** The most dangerous bug in a sync tool is to confuse "I could not look" with "it is gone". OneDrive placeholders look like files, but reading one downloads it.

**Verification.** Core tests on temporary folders and with a fake file system.

| | Statement |
|---|---|
| C1 | A-SCAN-1 MUST list every file and folder below a place with relative path, size, modified time in UTC and attributes, without opening files. |
| C2 | A-SCAN-1 MUST mark a folder that cannot be read as unknown, and A-CORE-1 MUST NOT plan any action for a path below an unknown folder. |
| C3 | A-SCAN-1 MUST leave out `.backsync`, `.backsync-drive`, `BackSync Checkpoints`, and names that match the common patterns: `~$*`, `*.tmp`, `*.backsync-part`, `Thumbs.db`, `desktop.ini`, `.DS_Store`, `._*`, `$RECYCLE.BIN`, `System Volume Information`. |
| C4 | A-SCAN-1 MUST list links to other folders and files as skipped and MUST NOT follow them. |
| C5 | A-SCAN-1 MUST list a file whose contents are online only as skipped, MUST NOT read it, and A-CORE-1 MUST NOT treat it as deleted. |
| C6 | A-SCAN-1 MUST handle paths longer than 260 characters. |
| C7 | A file that is left out or skipped on one side MUST NOT be removed or replaced on the other. |
| V1 | Removing the read permission from a subfolder leads to no removals on the other side. |

---

### R-SCN-002 — When to look again

**Requires:** R-SCN-001, R-PLC-003

**Requirement.** Notices give speed: a saved file is on its way after five quiet seconds. Full scans give certainty: they find what notices missed.

**Rationale.** Windows may drop notices when many arrive at once, and a NAS may not send any. The interval grows with the duration of a scan, so that an old NAS is busy with scans less than a tenth of the time.

**Verification.** Core tests with a fake clock and fake notices.

| | Statement |
|---|---|
| C1 | A-SCAN-1 MUST watch each present folder of an automatic task whose changes matter: the original of a backup, and both folders of a "same" task. |
| C2 | A-RUN-1 MUST handle a hinted path once its size and time have been unchanged for 5 seconds. |
| C3 | A-RUN-1 MUST run a full scan of a link when it is created, when one of its places arrives, when BackSync starts, after sleep, and after a watcher reports an error or lost notices. |
| C4 | A-RUN-1 MUST run a full scan of a link with a network place every 15 minutes, or every ten times the duration of the last scan when that is longer. |
| C5 | A-RUN-1 MUST run a full scan of every other link every 6 hours. |
| C6 | A-SCAN-1 MUST start a watcher again that has stopped, after the full scan has begun. |
| V1 | With all notices suppressed, every change still arrives after the next full scan. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.2.0 | 2026-12-25 | Page created |
