---
id: R-RST-001
title: Showing what changed since a checkpoint
status: active
version: 0.2.0
rev: 0
page: REQ.RST
slot: reqs
order: 30
source: [F-RST-1.C1, F-RST-1.AC1, F-RST-1.AC2]
constrained_by: [A-CHK-1]
design: [SCR-REST-01.E1, SCR-REST-01.E2, SCR-REST-01.E3, SCR-REST-01.E4, SCR-REST-01.S1, SCR-REST-01.S3]
requires: [R-CHK-001, R-SCN-001]
hash: 478f38e45f13
pins: [specification@0.4.24]
---

C1: A-CHK-1 MUST list as deleted each file of the checkpoint that is not in the folder now.
C2: A-CHK-1 MUST list as changed each file whose size differs, or whose time differs by more than 2 seconds and whose contents differ.
C3: A-CHK-1 MUST NOT list files below a folder that cannot be read now as deleted.
C4: A-UI-1 MUST show for each file the date and size then and now, and filter by name.
C5: A-UI-1 MUST open an old version from a temporary read-only copy.
C6: A-UI-1 MUST show the first results within 5 seconds for a checkpoint of 50,000 files on an internal disk.
V1: A file that was only copied anew, with the same contents, is not listed as changed.
<!-- file: TC-1.md -->
---
id: TC-1
title: Deleted, changed and the same
verifies: [C1, C2, C3]
---

Given one file each that was deleted, changed, touched without a change, and hidden in an unreadable folder, then the lists hold one deleted and one changed file.
<!-- file: TC-2.md -->
---
id: TC-2
title: Showing and opening
verifies: [C4, C5, C6]
---

Given a list with 50,000 files, then the first rows appear within 5 seconds, and typing part of a name filters them.
When an old version is opened and saved by another program, then the checkpoint is unchanged.
<!-- file: prose.md -->
**Requirement.** The question "what is missing or different?" is answered first; the full list is there too.

A renamed file appears as deleted under its old name.

**Rationale.** People look for something they miss; they do not browse backups.

**Verification.** Core tests with small trees, and one timing test.
