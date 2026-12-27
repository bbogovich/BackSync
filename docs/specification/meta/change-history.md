---
title: Change history
spec_version: 0.1.0
status: approved
updated: 2026-01-01
page_id: META.CHANGES
---

# Change history

Every version, newest first, with every page it changed. Generated from `changes/` by `vio-docs build`.

| Version | Date | Pages | Summary |
|---|---|---|---|
| 0.4.36 | 2026-12-27 | `REQ.RUN` | R-RUN-001.TC-2 names its tests; nothing required changes |
| 0.4.35 | 2026-12-27 | `REQ.RUN` | as built (#45): the rest of a run on request waits for its place |
| 0.4.34 | 2026-12-27 | `ARCH.1`, `ARCH.3`, `REQ.RUN` | R-RUN-004 and ADR-9: BackSync installs, updates and removes itself; R-RUN-001: starting with Windows as built (#31) |
| 0.4.33 | 2026-12-27 | `ARCH.2`, `REQ.CPY`, `REQ.DAT`, `REQ.SCN` | as built (#30): files to leave out and what happens when the list changes, the copy of the settings on each backup drive, loading it on a new computer, about and report |
| 0.4.32 | 2026-12-27 | `REQ.RUN` | As built: Show me first, the preview of what a run would do |
| 0.4.31 | 2026-12-27 | `ARCH.1`, `ARCH.2`, `REQ.HLT` | Check what is really on a drive: what counts as damaged and what is not compared, going on after a stop, giving way to runs, Copy them again, a reminder after 6 months |
| 0.4.30 | 2026-12-27 | `ARCH.2`, `REQ.HLT` | The history as built (#27) |
| 0.4.29 | 2026-12-27 | `ARCH.2`, `REQ.RST` | Putting files back as built (#26) |
| 0.4.28 | 2026-12-27 | `REQ.RST` | R-RST-001 as built: a file that could not be looked at is not known, never deleted (#25) |
| 0.4.27 | 2026-12-27 | `REQ.CHK`, `REQ.HLT`, `REQ.RUN` | Checkpoints repeat every week, month or three months, one for several missed periods, when the drive is back; paced after a failure, whole or not at all on low battery |
| 0.4.26 | 2026-12-27 | `ARCH.2`, `REQ.CHK`, `REQ.CPY`, `REQ.HLT` | Checkpoints as built (#23) |
| 0.4.25 | 2026-12-27 | `REQ.CPY`, `REQ.SAF` | as built: what an answer or Put them back sets aside keeps its own days, 30 at least, and the texts say so (#43) |
| 0.4.24 | 2026-12-27 | `ARCH.1`, `ARCH.2`, `REQ.CPY`, `REQ.PLC`, `REQ.RUN`, `REQ.SAF` | specification audit (#35): documents as built, two-way battery test case, suspects settled |
| 0.4.23 | 2026-12-26 | `ARCH.2`, `REQ.RUN` | as built (#22): runs start by themselves, the pause, the page of a task and the switch for the battery |
| 0.4.22 | 2026-12-26 | `REQ.PLC`, `REQ.SCN` | as built (#21): finding changes by notices and by regular scans |
| 0.4.21 | 2026-12-26 | `REQ.UI` | As built: setting up a task in four steps |
| 0.4.20 | 2026-12-26 | `ARCH.2`, `REQ.SAF` | as built (#19): questions about files are stored, shown and answered, and an answer counts only for the versions shown |
| 0.4.19 | 2026-12-26 | `REQ.SAF` | Test cases for the hold on large changes (#18) |
| 0.4.18 | 2026-12-26 | `ARCH.2`, `REQ.BAK`, `REQ.SAF` | Unusually large changes are held until the user goes ahead or puts them back (#18) |
| 0.4.17 | 2026-12-26 | `REQ.CPY`, `REQ.SYN` | The first match, as built (#17) |
| 0.4.16 | 2026-12-26 | `REQ.UI` | What the log leaves out, as built (#16) |
| 0.4.15 | 2026-12-26 | `REQ.SAF` | As built (#15): folder pairs that cannot work |
| 0.4.14 | 2026-12-26 | `REQ.CPY` | As built (#14): names are judged by the rules of Windows and compared in one Unicode form, and what a drive cannot hold is skipped and never taken for deleted |
| 0.4.13 | 2026-12-26 | `REQ.BAK` | Back up to several drives, each with its own memory, date, reminder and first run (#13) |
| 0.4.12 | 2026-12-26 | `REQ.PLC` | As built (#12): unplugging a drive from the window, the menu and Windows |
| 0.4.11 | 2026-12-26 | `ARCH.1`, `REQ.PLC` | as built (#11): arrivals and departures of drives and the NAS, and the window Drives and places |
| 0.4.10 | 2026-12-26 | `ARCH.1`, `ARCH.2`, `REQ.PLC` | As built (#10): how an external drive is recognised, set up, replaced and asked about |
| 0.4.9 | 2026-12-26 | `ARCH.2`, `REQ.HLT` | As built (#9): status worked out from stored facts and the clock; late backups named and notified |
| 0.4.8 | 2026-12-26 | `REQ.BAK` | As built (#8): the first-run answer, conflicts, what stays and folder times of a backup |
| 0.4.7 | 2026-12-26 | `REQ.SYN` | Two-way sync as built (#7): what keeps a folder, names that differ only in case, and files missing after a run was cut off |
| 0.4.6 | 2026-12-26 | `REQ.CPY` | As built (#6): copying safely and setting files aside |
| 0.4.5 | 2026-12-26 | `REQ.SCN` | Listing a folder as built (#5): case, folders that match a pattern, and reparse points that are no links |
| 0.4.4 | 2026-12-26 | `ARCH.1`, `ARCH.2`, `REQ.PLC` | Places as built: copied and damaged markers, places without a marker (#4) |
| 0.4.3 | 2026-12-26 | `ARCH.3` | As built (#3): the licences of the SQLite packages are confirmed |
| 0.4.2 | 2026-12-26 | `ARCH.1` | The Windows layer provides the single running instance |
| 0.4.1 | 2026-12-25 | `REQ.UI` | Choose a NAS folder by its network path |
| 0.4.0 | 2026-12-25 | `REQ.PLC` | SRC-3: NAS by network path, USB letters by order of attachment |
| 0.3.0 | 2026-12-25 | `ARCH.1`, `ARCH.2`, `ARCH.3`, `REQ.CHK`, `REQ.CPY`, `REQ.HLT` | Answers of SRC-2 taken in: exFAT, full-copy checkpoints, mapped NAS shares |
| 0.2.0 | 2026-12-25 | `ARCH.1`, `ARCH.2`, `ARCH.3`, `REQ.BAK`, `REQ.CHK`, `REQ.CPY`, `REQ.DAT`, `REQ.HLT`, `REQ.PLC`, `REQ.RST`, `REQ.RUN`, `REQ.SAF`, `REQ.SCN`, `REQ.SYN`, `REQ.UI` | BackSync defined from SRC-1: specification |
| 0.1.0 | 2026-01-01 | `index.md`, `meta/change-history.md` | Initialized. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.1.0 | 2026-01-01 | Page created |
