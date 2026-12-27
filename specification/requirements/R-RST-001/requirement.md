---
id: R-RST-001
title: Showing what changed since a checkpoint
status: active
version: 0.4.28
rev: 1
page: REQ.RST
slot: reqs
order: 30
source: [F-RST-1.C1, F-RST-1.AC1, F-RST-1.AC2]
constrained_by: [A-CHK-1]
design: [SCR-REST-01.E1, SCR-REST-01.E2, SCR-REST-01.E3, SCR-REST-01.E4, SCR-REST-01.S1, SCR-REST-01.S3]
requires: [R-CHK-001, R-SCN-001]
hash: 34e3498910a8
pins: [specification@0.4.24]
refs: [A-CHK-1, A-UI-1]
---

C1: A-CHK-1 MUST list as deleted each file of the checkpoint that is not in the folder now.
C2: A-CHK-1 MUST list as changed each file whose size differs, or whose time differs by more than 2 seconds and whose contents differ.
C3: A-CHK-1 MUST NOT list as deleted or changed a file that it could not look at, because the folder is away, cannot be read, is a link or is only online; it MUST give it as not known, with the reason.
C4: A-UI-1 MUST show for each file the date and size then and now, and filter by name.
C5: A-UI-1 MUST open an old version from a temporary read-only copy.
C6: A-UI-1 MUST show the first results within 5 seconds for a checkpoint of 50,000 files on an internal disk.
V1: A file that was only copied anew, with the same contents, is not listed as changed.
