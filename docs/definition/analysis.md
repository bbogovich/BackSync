---
title: "Requirements analysis"
def_version: 0.2.0
status: draft
updated: 2026-12-25
page_id: OV.1
---

# Requirements analysis

This page tests the request against known practice and existing tools, and records what follows from it. Web sources were checked on 2026-12-25. A statement marked *(unverified)* comes from general knowledge and was not confirmed in a source.

## What the request really asks for

The request lists nine kinds of sync. They come down to **three purposes** (keep the same, back up live, freeze) between **three kinds of place** (computer, NAS, USB drive). Whether a place is always there, and whether a task runs by itself, are properties that apply to all of them. So the app needs one engine with three behaviours, not nine features, and the user needs to choose among three words, not nine.

## Sync is not backup

Mirroring and live backup copy mistakes as faithfully as work. If a folder is deleted by accident, or its files are damaged, a live backup is wrong within a minute. Only the checkpoints protect against a mistake noticed late.

CISA describes the [3-2-1 rule](https://www.cisa.gov/back-government-data) as a trusted guideline: three copies, on two kinds of storage, one of them off-site. For this home:

| Copy | Where | Protects against |
|---|---|---|
| 1 | Laptop | — |
| 2 | NAS, kept the same | Loss or failure of the laptop |
| 3 | USB drive at home, live backup | Failure of the NAS or the laptop |
| 4 | Second drive, off-site, live backup | Fire, theft |
| + | Checkpoints on either drive | Mistakes noticed late, damaged files |

Files that exist **only on the NAS** start with one copy, so backing up those folders is the most urgent task of all. BackSync covers the chosen folders, a couple of GB. The full dump of the NAS, about 500 GB, is made by the WD tools to a drive on the NAS and is outside BackSync.

## Findings that shaped the product

**1. Silent failure is the real enemy.** The NAS backup did not fail loudly; it just stopped. BackSync therefore treats the time since the last checked success as its main status, and never reports success it has not verified. → [F-HLT-1](features/health.md)

**2. "Which file is newer" is the wrong question.** Clocks on a NAS, a Mac and a laptop differ, and some file systems store times coarsely. Two-way tools such as [Unison](https://raw.githubusercontent.com/bcpierce00/unison/documentation/unison-manual.html) instead keep a record of the last agreed state, pass on changes made on one side and show the user changes made on both. BackSync does the same. → [F-MIR-1](features/mirror.md)

**3. The first sync has no such record.** The copies here have already drifted. Without a record a missing file could be new or deleted, so the first sync only adds, and asks about differences. → [F-MIR-2](features/mirror.md)

**4. A missing drive must never look like an empty folder.** That mistake would delete a whole backup. A place counts as present only when its marker is found. → [F-PLC-3](features/places.md)

**5. A drive needs more than one identifier.** The request names the partition name and serial number. Each is weak alone:

| Identifier | Weakness |
|---|---|
| Drive letter | Changes with the order of connection |
| Partition name | Two drives can share one; the user can change it |
| Partition serial number | 32 bits, set when formatting, and [can be changed or copied](https://www.2brightsparks.com/resources/articles/file-system-terminology.html) |
| Hardware serial number | Belongs to the drive or its case; some USB cases report none, or the same one for every unit *(unverified; test on the actual drives)* |
| Windows volume GUID | Made by Windows for finding volumes; [assigned at installation and at formatting](https://learn.microsoft.com/en-us/windows/win32/fileio/naming-a-volume), and a volume can have several |
| Marker file written by BackSync | Copied along when a drive is cloned |

Together, marker and partition serial number tell all likely cases apart, with the hardware serial number as a witness. Doubt leads to a question, not to copying. One case is not told apart: a sector-by-sector copy connected without its original carries both and is taken for it. → [F-PLC-2](features/places.md)

**6. Change notices from a network drive cannot be trusted alone.** Windows can notify an app of changes on a share, but events can be lost when the [notification buffer overflows](https://learn.microsoft.com/en-us/dotnet/fundamentals/runtime-libraries/system-io-filesystemwatcher), and a notice cannot arrive while the laptop is asleep or away. Notices make BackSync quick; regular full comparisons make it right. → [F-RUN-3](features/running.md)

**7. OneDrive may already be involved.** Windows 11 often keeps Documents, Desktop and Pictures in OneDrive, where some files are only placeholders. Reading one [downloads it](https://learn.microsoft.com/en-us/windows-hardware/drivers/ifs/placeholders_guidance). BackSync does not read placeholders; it lists them as not backed up. → [F-HLT-1](features/health.md)

## Risks in this particular home

| Risk | Why it matters | What to do |
|---|---|---|
| **USB drive letters depend on the order of attachment** | The same drive can be E: today and F: tomorrow, and another drive can then be E: (SRC-3) | BackSync never uses the letter to recognise a drive. It reads its hidden marker on the drive and compares the serial number; in doubt it asks and writes nothing |
| **Windows 11 (24H2 and later) refuses some older NAS connections** | It [requires signed connections by default, and guest access is off on Pro](https://techcommunity.microsoft.com/blog/filecab/accessing-a-third-party-nas-with-smb-in-windows-11-24h2/4154300) | Prefer an account with a password on the NAS. BackSync never weakens Windows security settings; it explains the problem |
| **The full copy of the NAS relies on the WD software** | About 500 GB are dumped by the WD tools to a drive on the NAS. These are the tools that silently stopped for nearly four years, and files that are not in a BackSync task have no other copy | After each dump, and once a month, open that drive and look for a file changed this week. Put everything that cannot be replaced into a BackSync task as well |
| **The USB drives are formatted as exFAT** | exFAT holds large files and works on both Windows and the Mac, but it has no [hard links](https://learn.microsoft.com/en-us/windows/win32/fileio/hard-links-and-junctions) and is less forgiving when a drive is pulled out while writing | Each checkpoint is a full copy, about 2 GB. Always use **Unplug** first |
| **The Mac leaves its own small files on the NAS** | `.DS_Store` and `._` files would travel everywhere | Left out by default |

## Existing tools

| Tool | Covers | Falls short here |
|---|---|---|
| **Robocopy** (in Windows) | One-way copies. `/MIR` also [deletes what is gone from the source](https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/robocopy) | No two-way sync, no drive identity, command line; a wrong path can empty a backup |
| **File History** (in Windows) | Versions of files from libraries, desktop and similar folders | One-way and one drive at a time; not a choice of any folder pair *(limits unverified)* |
| **FreeFileSync with RealTimeSync** | Two-way with a database, mirrors, versions. Finds a drive [by partition name](https://freefilesync.org/manual/html/variable-drive-letters.html) | The closest match. The name alone identifies a drive, the background part is a [separate program](https://freefilesync.org/manual/html/realtimesync.html), its vocabulary is technical, and overdue backups are not its focus *(last point unverified)* |
| **SyncBackFree** | One-way and two-way profiles | [Files in use need a paid edition](https://www.2brightsparks.com/compare.html); many options |
| **Syncthing** | Continuous sync between devices | Runs on each device, so an old NAS cannot take part; not made for drives that are unplugged |
| **rsync** | The model named in the request, including hard-linked dated copies | Not part of Windows; command line |

**Conclusion.** FreeFileSync could do most of the copying today, and is a sensible stopgap. What no tool in the list gives this user is the combination: plain purposes, certain recognition of drives, one overall "am I protected?", and restoring by "what changed or disappeared". That combination is the reason to build BackSync, and it is where the effort should go.

## Recommended setup

1. **Keep the same:** laptop folder and NAS folder.
2. **Backup:** the laptop folder to the home USB drive *and* the off-site drive (one task, two drives).
3. **Backup:** the NAS-only folders to the same two drives.
4. **Checkpoint** of both, once a month, on the home drive.

The USB drive gets its files from the laptop directly, not through the NAS, so that backup continues if the NAS fails. [Tutorial 12](../design/tutorials/12-whole-home.md) builds this step by step.

## Added to the request

These were not asked for. Each can be dropped without affecting the rest.

| Addition | Reason |
|---|---|
| Set aside replaced and removed files for 30 days (F-SAF-3) | Live copies repeat mistakes |
| Stop before a large change (F-SAF-2) | Accidental deletion, failing disks, ransomware |
| Reminder when a backup is getting old (F-HLT-1) | The four silent years |
| Check a backup by reading it (F-HLT-2) | Drives fail slowly |
| Careful first match (F-MIR-2) | The copies have already drifted |

## Questions answered

| Question | Answer (SRC-2) | Effect |
|---|---|---|
| How is the NAS reached? | By its network path (SRC-3) | A network path and a letter mapped to one both work: BackSync keeps the address, not the letter. Only a letter whose address Windows cannot name is kept as a letter |
| Is the off-site drive USB or network? | USB | Works as designed |
| How are the drives formatted? | exFAT | Checkpoints are full copies, without hard links |
| How much data? | A couple of GB in BackSync; 500 GB in a separate dump by the WD tools | Runs and checks are short |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.2.0 | 2026-12-25 | Page created |
| 0.3.0 | 2026-12-25 | Answers of SRC-2 taken in |
| 0.4.0 | 2026-12-25 | NAS by network path; USB letters as a risk of their own (SRC-3) |
| 0.4.1 | 2026-12-26 | How the NAS is reached, as built: mapped letters work too (#11) |
| 0.4.2 | 2026-12-27 | A copied drive on its own is taken for the original, as built (#35) |
