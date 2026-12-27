---
title: "Features: Live backup"
def_version: 0.4.2
status: draft
updated: 2026-12-27
page_id: FEAT.BAK
---

# Features: Live backup

### F-BAK-1 — Keep a backup up to date

**Requires:** F-PLC-1, F-PLC-3

**Problem.** The NAS was supposed to back itself up to a drive and silently stopped for almost four years.

**Change.** The laptop does the job instead: it reads the NAS and writes to a drive connected to the laptop, and it says when it last succeeded (F-HLT-1). The backup is a plain copy of the folder, so it stays useful even without BackSync.

A backup that always equals the original also repeats mistakes: delete a folder by accident and the backup deletes it too. F-SAF-2 and F-SAF-3 soften that, and checkpoints (F-CHK-1) solve it.

**F-BAK-1.UC-1 — Keep a copy of a folder on another drive**

**Actor:** the user.

**Precondition:** a drive with enough room.

**Goal:** survive the loss of the laptop.

**Outcome:** the drive holds the current files.

**F-BAK-1.UC-2 — Back up the NAS through the laptop**

**Actor:** the user.

**Precondition:** the NAS and the drive can both be reached.

**Goal:** a backup of files that exist only on the NAS.

**Outcome:** the drive holds the NAS folder's current files.

| | Statement |
|---|---|
| G1 | A second copy of a folder always shows the folder as it is now. |
| C1 | Changes go one way only, from the original to the backup; the original is never changed. |
| C2 | The original may be on the laptop or on the NAS; the backup may be on a USB drive, a NAS or another folder. |
| C3 | Files changed or added inside the backup by hand are put back to match the original. |
| AC1 | After an update, the backup holds exactly the files of the original, apart from those BackSync lists as skipped and the temporary and system files it always leaves out, such as Thumbs.db and the Mac's ._ files (UC-1). |
| AC2 | No file of the original is changed, renamed or deleted by a backup (UC-1). |
| AC3 | A NAS folder with no copy on the laptop is backed up to a USB drive connected to the laptop (UC-2). |
| AC4 | The backup can be opened and copied in File Explorer on any Windows computer, without BackSync (UC-1). |
| AC5 | The first run into a folder that already holds files which it would replace or remove says how many and changes nothing there until the user agrees (UC-1). |

### F-BAK-2 — Back up to more than one drive

**Requires:** F-BAK-1, F-PLC-2

**Problem.** One backup beside the computer does not survive a burglary or a fire.

**Change.** The same task feeds a drive that stays at home and one that lives elsewhere. Each has its own memory of where it was, so nobody has to track which drive has what. The off-site one is a USB drive that is brought home now and then.

**F-BAK-2.UC-1 — Alternate between two backup drives**

**Actor:** the user.

**Precondition:** both drives are set up for the same folder.

**Goal:** two independent backups.

**Outcome:** the connected drive is current and the other's age is known.

**F-BAK-2.UC-2 — Refresh the off-site copy**

**Actor:** the user.

**Precondition:** the off-site drive was brought home.

**Goal:** bring it up to date and take it away again.

**Outcome:** the off-site copy is current and its next reminder is set.

| | Statement |
|---|---|
| G1 | One folder has several backups, usually with only one drive connected at a time. |
| C1 | One backup task can have several destinations, and each is kept up to date separately. |
| C2 | A drive that has been away gets everything it missed, however long that was. |
| C3 | A drive marked as kept somewhere else has its own, longer reminder time, 45 days unless changed. |
| AC1 | With two drives set up and one connected, that one is brought up to date and the other is shown as away with its last date (UC-1). |
| AC2 | A drive reconnected after two months ends up equal to the original, including deletions (UC-1). |
| AC3 | A second drive can be added to an existing backup without starting the first one again (UC-1). |
| AC4 | An off-site drive is not reported as late before its own reminder time has passed (UC-2). |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.2 | 2026-12-27 | audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
