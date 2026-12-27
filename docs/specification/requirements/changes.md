---
title: "Requirements: Finding changes"
spec_version: 0.4.33
status: draft
updated: 2026-12-27
page_id: REQ.SCN
---

# Requirements: Finding changes

### R-SCN-001 — Listing a folder

**Requires:** R-PLC-001

**Requirement.** A scan is a list of names, sizes and times. What it could not see it says so, and nothing is concluded from it.

**Rationale.** The most dangerous bug in a sync tool is to confuse "I could not look" with "it is gone". OneDrive placeholders look like files, but reading one downloads it.

A link and a file of OneDrive look alike in a listing: both are reparse points. Only the kind of the reparse point tells them apart, and Windows gives it without opening the file. Without that difference every file of a OneDrive folder would be skipped as a link.

A name that is left out is a third thing that must not be confused with "it is gone". A run of two folders that are kept the same therefore forgets what it knew about such files: otherwise a file that one side lost meanwhile would be removed from the other when the name comes back. A backup keeps what it knew, because its original always decides, and what it replaces is set aside.

Bringing files back does not follow the list of the user: what is on a drive can always be brought back.

**Verification.** Core tests on temporary folders, with listings that are changed on the way to stand for OneDrive and for a folder that cannot be read. What Windows itself reports is checked by hand (TC-M1).

| | Statement |
|---|---|
| C1 | A-SCAN-1 MUST list every file and folder below a place with relative path, size, modified time in UTC and attributes, without opening files. |
| C2 | A-SCAN-1 MUST mark a folder that cannot be read as unknown, and A-CORE-1 MUST NOT plan any action for a path below an unknown folder. |
| C3 | A-SCAN-1 MUST always leave out `.backsync`, `.backsync-drive`, `BackSync Checkpoints`, `*.backsync-part`, `$RECYCLE.BIN` and `System Volume Information`, and, unless the user has switched that off, the temporary and system files `~$*`, `*.tmp`, `Thumbs.db`, `desktop.ini`, `.DS_Store` and `._*`. |
| C4 | A-SCAN-1 MUST list links to other folders and files as skipped and MUST NOT follow them. |
| C5 | A-SCAN-1 MUST list a file whose contents are online only as skipped, MUST NOT read it, and A-CORE-1 MUST NOT treat it as deleted. |
| C6 | A-SCAN-1 MUST handle paths longer than 260 characters. |
| C7 | A file that is left out or skipped on one side MUST NOT be removed or replaced on the other. |
| C8 | A-SCAN-1 MUST compare names with the patterns of C3 and C10 without regard to upper and lower case, for files and folders at every level, and MUST leave out a matching folder with everything in it. |
| C9 | A-SCAN-1 MUST list as ordinary a file or folder that Windows marks as a reparse point but that stands for no other one, as OneDrive's do, and MUST treat one as a link when Windows cannot tell. |
| C10 | A-SCAN-1 MUST also leave out the names that the user has listed, in all tasks; `*` stands for any characters and `?` for one. A-UI-1 MUST refuse a name with a folder in it, one that no file can have, and one that would leave out nearly everything, and MUST say in words what a name means. |
| C11 | When the names to leave out change, nothing MUST look deleted because of it. While a name is left out, the copies on a backup stay as they are, and a comparison MUST say "not known" for them. When it is not left out any more, a backup goes on from what it knew; two folders that are kept the same are compared anew, and the user is asked where their files differ. |
| V1 | Removing the read permission from a subfolder leads to no removals on the other side. |

---

### R-SCN-002 — When to look again

**Requires:** R-SCN-001, R-PLC-003

**Requirement.** Notices give speed: a saved file is on its way after five quiet seconds. Full scans give certainty: they find what notices missed.

**Rationale.** Windows may drop notices when many arrive at once, and a NAS may not send any. The interval grows with the duration of a scan, so that an old NAS is busy with scans less than a tenth of the time.

A hint leads to an ordinary run, which scans both sides and decides from that. What BackSync writes itself is noticed too; it is recognised by comparing the file with what both sides last agreed on, so that a run does not cause the next one. A file that is written without a break, such as a log, would hold up all the others, so there is a limit to the wait.

**Verification.** Core tests with a fake clock and fake notices.

| | Statement |
|---|---|
| C1 | A-SCAN-1 MUST watch each present folder of an automatic task whose changes matter: the original of a backup, and both folders of a "same" task. |
| C2 | A-RUN-1 MUST handle a hinted path once its size and time have been unchanged for 5 seconds. |
| C3 | A-RUN-1 MUST run a full scan of a link when it is created, when one of its places arrives, when BackSync starts, after sleep, and after a watcher reports an error or lost notices. |
| C4 | A-RUN-1 MUST run a full scan of a link with a network place 15 minutes after the start of the last one, or after ten times the duration of the last scan when that is longer. |
| C5 | A-RUN-1 MUST run a full scan of every other link 6 hours after the start of the last one. |
| C6 | A-SCAN-1 MUST start a watcher again that has stopped, after the full scan has begun. |
| C7 | While other hinted paths of a link are still changing, A-RUN-1 MUST wait for them no longer than 30 seconds after the first one has come to rest. |
| C8 | A hint MUST NOT lead to a run when the file is as the link's last run left it, when its name is one that scans leave out, or when only the time of a folder has changed. |
| C9 | After a watcher was lost within a minute of its start, and after a run that an error ended, A-RUN-1 MUST wait 1 minute before the next full scan, and 1 minute longer for each time in a row, up to 15. |
| C10 | A folder that cannot be watched, and a drive whose removal Windows does not announce to BackSync, MUST be covered by full scans alone. |
| C11 | A paused task MUST NOT be watched, and its links MUST get a full scan when the pause ends. |
| C12 | A run that the user stopped MUST NOT be repeated before the next regular full scan, unless a new change is hinted. |
| V1 | With all notices suppressed, every change still arrives after the next full scan. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.33 | 2026-12-27 | as built (#30): files to leave out and what happens when the list changes, the copy of the settings on each backup drive, loading it on a new computer, about and report |
| 0.4.22 | 2026-12-26 | as built (#21): when hints lead to a run, pauses after failures, and watched folders on a drive |
| 0.4.5 | 2026-12-26 | as built (#5): patterns match in any case and at every level, and reparse points that are no links are listed |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.22 | 2026-12-26 | as built (#21): when hints lead to a run, pauses after failures, and watched folders on a drive |
| 0.4.5 | 2026-12-26 | as built (#5): patterns match in any case and at every level, and reparse points that are no links are listed |
| 0.2.0 | 2026-12-25 | Page created |
