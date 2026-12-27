---
id: R-SCN-001
title: Listing a folder
status: active
version: 0.4.33
rev: 2
page: REQ.SCN
slot: reqs
order: 50
source: [F-MIR-1.C3, F-HLT-1.C3, F-PLC-3.AC3]
constrained_by: [A-SCAN-1, A-WIN-1]
design: [SCR-SET-01.E3, DLG-SETUP-02.S4]
requires: [R-PLC-001]
hash: ae7fa1623f1a
refs: [A-CORE-1, A-SCAN-1, A-UI-1]
pins: [specification@0.4.24]
---

C1: A-SCAN-1 MUST list every file and folder below a place with relative path, size, modified time in UTC and attributes, without opening files.
C2: A-SCAN-1 MUST mark a folder that cannot be read as unknown, and A-CORE-1 MUST NOT plan any action for a path below an unknown folder.
C3: A-SCAN-1 MUST always leave out `.backsync`, `.backsync-drive`, `BackSync Checkpoints`, `*.backsync-part`, `$RECYCLE.BIN` and `System Volume Information`, and, unless the user has switched that off, the temporary and system files `~$*`, `*.tmp`, `Thumbs.db`, `desktop.ini`, `.DS_Store` and `._*`.
C4: A-SCAN-1 MUST list links to other folders and files as skipped and MUST NOT follow them.
C5: A-SCAN-1 MUST list a file whose contents are online only as skipped, MUST NOT read it, and A-CORE-1 MUST NOT treat it as deleted.
C6: A-SCAN-1 MUST handle paths longer than 260 characters.
C7: A file that is left out or skipped on one side MUST NOT be removed or replaced on the other.
C8: A-SCAN-1 MUST compare names with the patterns of C3 and C10 without regard to upper and lower case, for files and folders at every level, and MUST leave out a matching folder with everything in it.
C9: A-SCAN-1 MUST list as ordinary a file or folder that Windows marks as a reparse point but that stands for no other one, as OneDrive's do, and MUST treat one as a link when Windows cannot tell.
C10: A-SCAN-1 MUST also leave out the names that the user has listed, in all tasks; `*` stands for any characters and `?` for one. A-UI-1 MUST refuse a name with a folder in it, one that no file can have, and one that would leave out nearly everything, and MUST say in words what a name means.
C11: When the names to leave out change, nothing MUST look deleted because of it. While a name is left out, the copies on a backup stay as they are, and a comparison MUST say "not known" for them. When it is not left out any more, a backup goes on from what it knew; two folders that are kept the same are compared anew, and the user is asked where their files differ.
V1: Removing the read permission from a subfolder leads to no removals on the other side.
