---
id: R-PLC-001
title: Places and their markers
status: active
version: 0.2.0
rev: 0
page: REQ.PLC
slot: reqs
order: 10
source: [F-PLC-1.C1, F-PLC-1.AC1, F-PLC-1.AC2, F-PLC-1.AC3, F-PLC-1.AC4]
constrained_by: [A-PLACE-1, A-WIN-1, M-PLC-1]
design: [DLG-SETUP-02.E1, DLG-SETUP-02.E2, DLG-SETUP-02.S2]
hash: d667b2d108a6
---

C1: A-PLACE-1 MUST accept as a place any folder on an internal partition, on a network share, on a drive letter mapped by another program, and on an external drive.
C2: A-PLACE-1 MUST write `.backsync/place.json` with a new placeId, in a hidden folder, into each chosen folder that has none, and MUST reuse an existing one.
C3: A-PLACE-1 MUST store the network address instead of the letter when Windows can name the address behind a mapped letter.
C4: A-PLACE-1 MUST treat a place as present only when its folder can be read and its marker holds the expected placeId.
C5: A-PLACE-1 MUST refuse a destination, and either folder of a purpose "same" task, that cannot be written to.
C6: A-PLACE-1 MUST accept an original that cannot be written to for a backup or a checkpoint, and MUST then treat it as present only when it can be read and is not empty.
V1: With the marker removed from a folder, the place is reported as away and no run starts.
<!-- file: TC-1.md -->
---
id: TC-1
title: Marker written, reused and required
verifies: [C2, C4]
---

Given a folder without a marker, when it is chosen, then `.backsync/place.json` exists and holds the placeId.
When the same folder is chosen for a second task, then the placeId is the same.
When the marker is deleted or holds another id, then the place is away.
<!-- file: TC-2.md -->
---
id: TC-2
title: Kinds of folder
verifies: [C1, C3]
---

Given a fake Windows layer that names \\nas\docs behind N:, when N:\Letters is chosen, then \\nas\docs\Letters is stored.
Given a letter W: that has no network address, when W:\Archive is chosen, then W:\Archive is stored and accepted.
<!-- file: TC-3.md -->
---
id: TC-3
title: Folders that cannot be written to
verifies: [C5, C6]
---

Given a read-only folder, when it is chosen as a destination or for "same", then it is refused with the reason "cannot write".
When it is chosen as the original of a backup, then it is accepted; when it later reads as empty, then it is away.
<!-- file: prose.md -->
**Requirement.** A place is a folder with an identity of its own. BackSync puts a small hidden marker into it and later believes that it has found the folder only when the marker is there.

**Rationale.** An empty mount point, a different NAS at a hotel or a newly formatted drive can all answer under the old address. Without a marker they would look like a folder whose files were deleted.

**Verification.** Core tests use made-up places; a manual test covers the real NAS.
