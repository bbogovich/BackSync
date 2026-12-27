---
id: F-BAK-1
title: Keep a backup up to date
status: active
version: 0.2.0
rev: 0
page: FEAT.BAK
slot: features
order: 60
requires: [F-PLC-1, F-PLC-3]
source: [SRC-1]
hash: c4cfbafcd24d
---

G1: A second copy of a folder always shows the folder as it is now.
C1: Changes go one way only, from the original to the backup; the original is never changed.
C2: The original may be on the laptop or on the NAS; the backup may be on a USB drive, a NAS or another folder.
C3: Files changed or added inside the backup by hand are put back to match the original.
AC1: After an update, the backup holds exactly the files of the original, apart from those BackSync lists as skipped (UC-1).
AC2: No file of the original is changed, renamed or deleted by a backup (UC-1).
AC3: A NAS folder with no copy on the laptop is backed up to a USB drive connected to the laptop (UC-2).
AC4: The backup can be opened and copied in File Explorer on any Windows computer, without BackSync (UC-1).
<!-- file: prose.md -->
**Problem.** The NAS was supposed to back itself up to a drive and silently stopped for almost four years.

**Change.** The laptop does the job instead: it reads the NAS and writes to a drive connected to the laptop, and it says when it last succeeded (F-HLT-1). The backup is a plain copy of the folder, so it stays useful even without BackSync.

A backup that always equals the original also repeats mistakes: delete a folder by accident and the backup deletes it too. F-SAF-2 and F-SAF-3 soften that, and checkpoints (F-CHK-1) solve it.
<!-- file: usecases/UC-1.md -->
---
id: UC-1
title: Keep a copy of a folder on another drive
---

**Actor:** the user.

**Precondition:** a drive with enough room.

**Goal:** survive the loss of the laptop.

**Outcome:** the drive holds the current files.
<!-- file: usecases/UC-2.md -->
---
id: UC-2
title: Back up the NAS through the laptop
---

**Actor:** the user.

**Precondition:** the NAS and the drive can both be reached.

**Goal:** a backup of files that exist only on the NAS.

**Outcome:** the drive holds the NAS folder's current files.
