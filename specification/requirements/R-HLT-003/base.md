---
id: R-HLT-003
title: Checking a drive
status: active
version: 0.2.0
rev: 0
page: REQ.HLT
slot: reqs
order: 130
source: [F-HLT-2.C2, F-HLT-2.AC2, F-HLT-2.AC3]
constrained_by: [A-HLT-1, A-CHK-1]
design: [SCR-PLACE-01.E4, SCR-HIST-01.E4]
requires: [R-CHK-001, R-HLT-002]
hash: 339f864ceb36
---

C1: A-HLT-1 MUST read every file of the live backups and checkpoints on a drive and compare its SHA-256 with the stored one.
C2: A stored file shared by several checkpoints MUST be read once.
C3: A-HLT-1 MUST report each file that is missing, unreadable or different, or the number of files that are fine.
C4: A check MUST be possible to stop, and MUST go on from there later, also after a restart.
C5: "Copy them again" MUST replace damaged files of a live backup from the original, when that is unchanged since; damaged files of a checkpoint MUST only be named.
C6: A-UI-1 MUST remind the user once when a drive has not been checked for 6 months.
C7: A check MUST give way to runs that need the drive.
C8: For a file of a live backup without a stored SHA-256, A-HLT-1 MUST compare the contents with the original when that is present and unchanged, and store the result.
V1: Changing one byte of a backed-up file on the drive, without changing its date, is found.
<!-- file: TC-1.md -->
---
id: TC-1
title: Finding damage
verifies: [C1, C2, C3, C5, C8]
---

Given one changed byte, one missing file and one shared file in 3 checkpoints, then the first two are reported, and the shared one was read once.
Given a backed-up file without a stored fingerprint, then it is compared with the original and its fingerprint is stored.
"Copy them again" repairs the live backup and leaves the checkpoints alone.
<!-- file: TC-2.md -->
---
id: TC-2
title: Stopping, giving way, reminding
verifies: [C4, C6, C7]
---

Given a check stopped at 40% and a restart, then it goes on at 40%.
Given a run for the same drive, then the check waits.
After 6 months there is one reminder.
<!-- file: prose.md -->
**Requirement.** The check reads what was written, all of it.

**Rationale.** A drive can lose data without any message. Comparing names and dates would not notice.

**Verification.** Core tests with a changed byte.
