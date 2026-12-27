---
id: R-PLC-001
title: Places and their markers
status: active
version: 0.4.4
rev: 1
page: REQ.PLC
slot: reqs
order: 10
source: [F-PLC-1.C1, F-PLC-1.AC1, F-PLC-1.AC2, F-PLC-1.AC3, F-PLC-1.AC4]
constrained_by: [A-PLACE-1, A-WIN-1, M-PLC-1]
design: [DLG-SETUP-02.E1, DLG-SETUP-02.E2, DLG-SETUP-02.S2]
hash: cea92f28582e
refs: [A-PLACE-1]
pins: [specification@0.4.24]
---

C1: A-PLACE-1 MUST accept as a place any folder on an internal partition, on a network share, on a drive letter mapped by another program, and on an external drive.
C2: A-PLACE-1 MUST write `.backsync/place.json` with a new placeId, in a hidden folder, into each chosen folder that has none, and MUST reuse an existing one.
C3: A-PLACE-1 MUST store the network address instead of the letter when Windows can name the address behind a mapped letter.
C4: A-PLACE-1 MUST treat a place as present only when its folder can be read and its marker holds the expected placeId.
C5: A-PLACE-1 MUST refuse a destination, and either folder of a purpose "same" task, that cannot be written to.
C6: A-PLACE-1 MUST accept an original that cannot be written to for a backup or a checkpoint, and MUST then treat it as present only when it can be read and is not empty.
C7: A-PLACE-1 MUST refuse a folder whose marker belongs to a known place that is still present at another path.
C8: A-PLACE-1 MUST treat a marker that holds no valid placeId as missing, and MUST treat a place whose marker cannot be read for another reason as away.
V1: With the marker removed from a folder, the place is reported as away and no run starts.
