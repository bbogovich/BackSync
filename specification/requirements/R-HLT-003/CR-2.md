---
id: R-HLT-003.CR-2
target: R-HLT-003
kind: revision
version: 0.4.31
date: 2026-12-27
issue: "#28"
summary: "as built (#28): checking a drive, what counts as damaged, copying again, giving way, the reminder"
from: 0c9ec1514b08
to: e95c681f8140
---

## Clauses

@ C1 edit
~ A-HLT-1 MUST read every file of the live backups and checkpoints on a drive {+or network place +}and compare its SHA-256 with the stored [-one.-]{+one; folders that are kept the same are no live backup and are not read.+}
@ C4 edit
~ A check MUST be possible to stop, and MUST go on from there later, also after a [-restart.-]{+restart; it never goes on by itself.+}
@ C6 replace
- A-UI-1 MUST remind the user once when a drive has not been checked for 6 months.
+ A-UI-1 MUST remind the user once when a drive has not been checked for 6 months, counted from the start of the last complete check or, when there is none, from its first backup or checkpoint task; also when it is away, and not again until it has been checked.
@ C7 edit
~ A check MUST give way to runs {+and restores +}that need the drive.
@ C9 insert after C8
+ A file of a live backup whose size or time is not what the last run left, that is open, changes while it is read or is not stored on the drive, MUST be counted as not compared, never as damaged; files that BackSync did not put there are ignored. A file of a checkpoint that differs from its list in any way is damaged.
@ C10 insert after C9
+ When the drive or network place is gone, the check MUST end where it was, with nothing named for what it could not read; a file counts as unreadable only after two attempts with the place still there.
@ C11 insert after C10
+ The last complete check MUST have a start and an end, and both are shown when they are more than a day apart; files that were added to a part already read are left to the next check, and the findings stay until they are copied again, their backup or checkpoint is gone, or a new check begins.
@ C12 insert after C11
+ "Copy them again" MUST copy only when the original has the size, the time and the SHA-256 of the last run and the copy is still the damaged one; it sets the damaged file aside (R-CPY-002), compares the copy before it gets the name, and tells each file that it left with the reason. A file without a stored SHA-256 that differs from its original is only named, because it is not known which of the two is right.
@ C13 insert after C12
+ To give way, a check MUST finish the file it reads, or give it up after 10 seconds, once for each file; it reads at least one file at each turn. "Unplug" ends it after the present file, and it can be continued later.
@ C14 insert after C13
+ Except for C12 and the stored SHA-256 of C8, a check MUST change nothing on the drive or in the originals.
@ C15 insert after C14
+ Its position MUST be saved at most every 5 seconds and at its end; a check keeps the computer awake only while it reads and only on mains power.

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -3,3 +3,3 @@
 title: Finding damage
-verifies: [C1, C2, C3, C5, C8]
+verifies: [C1, C2, C3, C5, C8, C9, C10, C12, C14]
 ---
@@ -8,2 +8,4 @@
 Given a backed-up file without a stored fingerprint, then it is compared with the original and its fingerprint is stored.
+Given a copy that the user changed, one that the task has not updated yet, an extra file and a drive that is pulled out, then none is named as damaged.
+Given an original that was changed, is gone or is damaged itself, then "Copy them again" leaves the copy as it is and says why.
 "Copy them again" repairs the live backup and leaves the checkpoints alone.
--- a/TC-2.md
+++ b/TC-2.md
@@ -3,3 +3,3 @@
 title: Stopping, giving way, reminding
-verifies: [C4, C6, C7]
+verifies: [C4, C6, C7, C11, C13, C15]
 ---
@@ -8,2 +8,3 @@
 Given a run for the same drive, then the check waits.
-After 6 months there is one reminder.
+Given "Unplug" during a check, then it ends after the file and can be continued.
+After 6 months there is one reminder, also for a drive that was never checked.
--- a/prose.md
+++ b/prose.md
@@ -4,2 +4,4 @@
 
-**Verification.** Core tests with a changed byte.
+**Limit.** The files are read as any program reads them, so Windows can answer from its memory for files that were copied or read shortly before. Such a read does not show what is on the drive. The page says so.
+
+**Verification.** Store tests on real files: a changed byte with the same date, a missing file, a drive that goes away, a stop and a restart, a run that needs the drive, and "Copy them again" with changed and damaged originals. Nothing was tried on Windows.
```
