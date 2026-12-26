---
id: R-PLC-002
title: Recognising a drive
status: active
version: 0.4.10
rev: 2
page: REQ.PLC
slot: reqs
order: 20
source: [F-PLC-2.C1, F-PLC-2.C3, F-PLC-2.AC1, F-PLC-2.AC2, F-PLC-2.AC3, F-PLC-2.AC4]
constrained_by: [A-PLACE-1, M-DRV-1, ADR-4]
design: [DLG-PLACE-01.E4, DLG-PLACE-01.S2, DLG-PLACE-01.S3]
requires: [R-PLC-001]
hash: b327812a301e
refs: [A-PLACE-1]
---

C1: A-PLACE-1 MUST write `.backsync-drive/drive.json` with a new driveId to the root of a drive when it is set up, and record its partition name, partition serial number, hardware serial number, model, format and size.
C2: A-PLACE-1 MUST recognise a drive when the marker's driveId and the partition serial number both match one known drive.
C3: When the marker is missing, A-PLACE-1 MUST recognise a drive whose partition serial number and hardware serial number both match one known drive, provided that no other connected drive could be that drive, and write the marker again.
C4: When the marker matches but the partition serial number does not, A-PLACE-1 MUST raise a question of kind unsureDrive.
C5: When two connected drives carry the same driveId, A-PLACE-1 MUST use neither and raise a question.
C6: When the marker is missing and at least one of the two serial numbers matches a known drive, but C3 does not apply, A-PLACE-1 MUST raise a question of kind unsureDrive.
C7: A-PLACE-1 MUST NOT use the drive letter, the partition name or the size to recognise a drive.
C8: No component MUST write to a drive while a question about it is open.
C9: A-PLACE-1 MUST take over the new partition name and serial numbers when the user answers that it is the known drive.
C10: When the marker holds a driveId that is not known, A-PLACE-1 MUST raise a question if one of the serial numbers matches a known drive, and otherwise treat the drive as unknown.
C11: When the marker exists but cannot be read at the moment, A-PLACE-1 MUST treat the drive as away, without a question and without replacing the marker.
C12: When the user has answered that a drive is something else, A-PLACE-1 MUST NOT use it or ask about it again until its marker or one of its serial numbers changes.
C13: When the user answers that a drive replaces the known one, A-PLACE-1 MUST give it a new driveId, move the places of the known drive to it, make and mark the backup folders on it, and forget the known drive and the baselines, runs and last success of the links concerned.
C14: A-PLACE-1 MUST refuse the answer of C13 when a folder it would mark carries the marker of another place.
C15: A-PLACE-1 MUST refuse the answers "the known drive" and "a replacement" while the known drive itself is connected and recognised.
C16: A-PLACE-1 MUST refuse to set up a drive that has no partition serial number, or that can be given no marker and reports no hardware serial number.
C17: When a place is stored with a drive letter, the letter does not belong to a readable disk that is not external, and an external drive is connected, A-PLACE-1 MUST look for the place's marker on the external drives and store the place with the drive that carries it, provided that exactly one does and that drive is recognised or unknown; otherwise the place is away.
V1: Exchanging the letters of two known drives changes no result.
