---
title: "BackSync Definition"
def_version: 0.2.0
status: draft
updated: 2026-12-25
page_id: HOME
---

# BackSync Definition

BackSync is a Windows 11 app that keeps folders the same in two places, keeps backups up to date and saves dated checkpoints. It lives beside the clock and is made for one person with limited technical knowledge.

## The situation

- A Windows 11 laptop holds most files and is where nearly all editing happens.
- An older WD My Cloud Home network drive (NAS) holds copies of many of them, plus some files that exist nowhere else. The copies drift apart.
- The NAS has its own USB backup. It was found not to have run for almost four years although it was set to run every night.
- External USB drives are connected to the laptop most of the time at home, and their drive letters change.
- A second drive should live elsewhere as an off-site copy, refreshed now and then.
- On the road there is neither NAS nor backup drive.
- A MacBook changes files on the NAS now and then.

## The three things it does

| Purpose, as the user sees it | What it means | Deleted files | Feature |
|---|---|---|---|
| **Keep two folders the same** | Changes on either side are repeated on the other | Deleted on both sides | [F-MIR-1](features/mirror.md) |
| **Keep a backup up to date** | The backup always equals the original | Deleted from the backup too | [F-BAK-1](features/backup.md) |
| **Save a checkpoint** | A dated copy that never changes | Still in the checkpoint | [F-CHK-1](features/checkpoints.md) |

And one thing to do when it matters: **get files back** ([F-RST-1](features/restore.md)).

## The requested scenarios

| Scenario in the request | Purpose | Where it is explained |
|---|---|---|
| Two-way between local folders | Keep two folders the same | [Tutorial 1](../design/tutorials/01-two-folders.md) |
| Two-way, local folder and network drive | Keep two folders the same | [Tutorial 2](../design/tutorials/02-laptop-and-nas.md) |
| Two-way, local folder and a USB drive that comes and goes | Keep two folders the same | [Tutorial 3](../design/tutorials/03-laptop-and-usb.md) |
| Two-way, network drive and USB drive | Keep two folders the same | [Tutorial 4](../design/tutorials/04-nas-and-usb.md) |
| Live backup | Keep a backup up to date | [Tutorial 5](../design/tutorials/05-live-backup.md) |
| Live backup to several drives | Keep a backup up to date, several drives | [Tutorial 6](../design/tutorials/06-several-drives.md) |
| Live backup of the NAS to a USB drive | Keep a backup up to date | [Tutorial 7](../design/tutorials/07-nas-backup.md) |
| Frozen backup | Save a checkpoint | [Tutorial 8](../design/tutorials/08-checkpoint.md) |
| Restore from a frozen backup | Get files back | [Tutorial 9](../design/tutorials/09-restore.md) |
| Catch-up after a trip | Any automatic task | [Tutorial 10](../design/tutorials/10-coming-home.md) |
| A conflict | Keep two folders the same | [Tutorial 11](../design/tutorials/11-conflict.md) |

## What it is not

- Not a copy of the whole computer: Windows and installed programs are not backed up, only chosen folders.
- Not access to the NAS over the internet. The NAS is used when it is on the same network, or reachable as if it were.
- Not a tool for several people editing the same files.
- Not encryption. A drive that leaves the house should be protected with BitLocker, which BackSync works with.

The [requirements analysis](analysis.md) explains the choices and what was added to the request.

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.2.0 | 2026-12-25 | Page created |
