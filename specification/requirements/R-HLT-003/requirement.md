---
id: R-HLT-003
title: Checking a drive
status: active
version: 0.4.31
rev: 2
page: REQ.HLT
slot: reqs
order: 130
source: [F-HLT-2.C2, F-HLT-2.AC2, F-HLT-2.AC3]
constrained_by: [A-HLT-1, A-CHK-1]
design: [SCR-PLACE-01.E4, SCR-HIST-01.E4]
requires: [R-CHK-001, R-HLT-002]
hash: e95c681f8140
refs: [A-HLT-1, A-UI-1, R-CPY-002]
---

C1: A-HLT-1 MUST read every file of the live backups and checkpoints on a drive or network place and compare its SHA-256 with the stored one; folders that are kept the same are no live backup and are not read.
C2: A-HLT-1 MUST show its progress in files and bytes, and the date of the last complete check.
C3: A-HLT-1 MUST report each file that is missing, unreadable or different, or the number of files that are fine.
C4: A check MUST be possible to stop, and MUST go on from there later, also after a restart; it never goes on by itself.
C5: "Copy them again" MUST replace damaged files of a live backup from the original, when that is unchanged since; damaged files of a checkpoint MUST only be named.
C6: A-UI-1 MUST remind the user once when a drive has not been checked for 6 months, counted from the start of the last complete check or, when there is none, from its first backup or checkpoint task; also when it is away, and not again until it has been checked.
C7: A check MUST give way to runs and restores that need the drive.
C8: For a file of a live backup without a stored SHA-256, A-HLT-1 MUST compare the contents with the original when that is present and unchanged, and store the result.
C9: A file of a live backup whose size or time is not what the last run left, that is open, changes while it is read or is not stored on the drive, MUST be counted as not compared, never as damaged; files that BackSync did not put there are ignored. A file of a checkpoint that differs from its list in any way is damaged.
C10: When the drive or network place is gone, the check MUST end where it was, with nothing named for what it could not read; a file counts as unreadable only after two attempts with the place still there.
C11: The last complete check MUST have a start and an end, and both are shown when they are more than a day apart; files that were added to a part already read are left to the next check, and the findings stay until they are copied again, their backup or checkpoint is gone, or a new check begins.
C12: "Copy them again" MUST copy only when the original has the size, the time and the SHA-256 of the last run and the copy is still the damaged one; it sets the damaged file aside (R-CPY-002), compares the copy before it gets the name, and tells each file that it left with the reason. A file without a stored SHA-256 that differs from its original is only named, because it is not known which of the two is right.
C13: To give way, a check MUST finish the file it reads, or give it up after 10 seconds, once for each file; it reads at least one file at each turn. "Unplug" ends it after the present file, and it can be continued later.
C14: Except for C12 and the stored SHA-256 of C8, a check MUST change nothing on the drive or in the originals.
C15: Its position MUST be saved at most every 5 seconds and at its end; a check keeps the computer awake only while it reads and only on mains power.
V1: Changing one byte of a backed-up file on the drive, without changing its date, is found.
