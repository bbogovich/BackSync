---
id: R-RUN-004
title: Installing, updating and removing
status: active
version: 0.4.34
rev: 0
page: REQ.RUN
slot: reqs
order: 110
source: [F-RUN-1.C1, F-RUN-1.AC1]
constrained_by: [A-UI-1, A-WIN-1, A-STORE-1, ADR-7, ADR-9]
design: [DLG-SET-03, DLG-SET-04]
requires: [R-RUN-001, R-DAT-001]
hash: 425feab59c5f
---

C1: A-UI-1 MUST install BackSync for the signed-in user without administrator rights, from a folder that contains .NET, only when every file on that folder's list is there.
C2: An installation MUST copy the new version completely beside the installed one before it changes anything, and until then the installed one MUST go on working.
C3: An update MUST ask a running BackSync to end as "Stop BackSync" does (R-RUN-001.C3), and MUST NOT end it by force; when it has not ended after a minute, nothing is changed.
C4: An update that fails MUST leave the installed version, its entries in Windows and its data as they were.
C5: A-UI-1 MUST NOT replace a newer version with an older one.
C6: Installing, updating and removing BackSync MUST NOT touch the user's files, backups, checkpoints, files that were set aside or the markers in the backup folders, and before a removal A-UI-1 MUST say that no backup runs any more.
C7: A removal MUST take away the program, its link in the Start menu, its entry in the list of installed apps and what Windows starts, and MUST keep settings and history unless the user chooses to delete them.
C8: The program's folder MUST NOT contain the data of BackSync, and a removal or update MUST NOT delete a file there that is not on the list of the program.
C9: After an update BackSync MUST be running again if it ran before.
V1: After a removal the backup on the drive has the same files as before.
