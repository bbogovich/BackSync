---
id: R-SCN-001
title: Listing a folder
status: active
version: 0.2.0
rev: 0
page: REQ.SCN
slot: reqs
order: 50
source: [F-MIR-1.C3, F-HLT-1.C3, F-PLC-3.AC3]
constrained_by: [A-SCAN-1, A-WIN-1]
design: [SCR-SET-01.E3, DLG-SETUP-02.S4]
requires: [R-PLC-001]
hash: 0eeb54164637
---

C1: A-SCAN-1 MUST list every file and folder below a place with relative path, size, modified time in UTC and attributes, without opening files.
C2: A-SCAN-1 MUST mark a folder that cannot be read as unknown, and A-CORE-1 MUST NOT plan any action for a path below an unknown folder.
C3: A-SCAN-1 MUST leave out `.backsync`, `.backsync-drive`, `BackSync Checkpoints`, and names that match the common patterns: `~$*`, `*.tmp`, `*.backsync-part`, `Thumbs.db`, `desktop.ini`, `.DS_Store`, `._*`, `$RECYCLE.BIN`, `System Volume Information`.
C4: A-SCAN-1 MUST list links to other folders and files as skipped and MUST NOT follow them.
C5: A-SCAN-1 MUST list a file whose contents are online only as skipped, MUST NOT read it, and A-CORE-1 MUST NOT treat it as deleted.
C6: A-SCAN-1 MUST handle paths longer than 260 characters.
C7: A file that is left out or skipped on one side MUST NOT be removed or replaced on the other.
V1: Removing the read permission from a subfolder leads to no removals on the other side.
<!-- file: TC-1.md -->
---
id: TC-1
title: Contents of a listing
verifies: [C1, C3, C6]
---

Given a tree with nested, empty and long-named folders and one file for each common pattern, then the listing holds the ordinary files and folders with size and UTC time, and none that matches a pattern.
<!-- file: TC-2.md -->
---
id: TC-2
title: Unreadable folder
verifies: [C2]
---

Given a folder with 50 known files that cannot be read, when a run is planned, then none of the 50 has an action, and the folder is reported as skipped.
<!-- file: TC-3.md -->
---
id: TC-3
title: Links and online-only files
verifies: [C4, C5, C7]
---

Given a link that points to its own parent, then the scan ends and lists the link as skipped.
Given a known file that has become online only, then it is not opened, and its copy on the other side stays.
<!-- file: prose.md -->
**Requirement.** A scan is a list of names, sizes and times. What it could not see it says so, and nothing is concluded from it.

**Rationale.** The most dangerous bug in a sync tool is to confuse "I could not look" with "it is gone". OneDrive placeholders look like files, but reading one downloads it.

**Verification.** Core tests on temporary folders and with a fake file system.
