---
id: R-PLC-002
title: Recognising a drive
status: active
version: 0.4.0
rev: 1
page: REQ.PLC
slot: reqs
order: 20
source: [F-PLC-2.C1, F-PLC-2.C3, F-PLC-2.AC1, F-PLC-2.AC2, F-PLC-2.AC3, F-PLC-2.AC4]
constrained_by: [A-PLACE-1, M-DRV-1, ADR-4]
design: [DLG-PLACE-01.E4, DLG-PLACE-01.S2, DLG-PLACE-01.S3]
requires: [R-PLC-001]
hash: e438fa581747
refs: [A-PLACE-1]
---

C1: A-PLACE-1 MUST write `.backsync-drive/drive.json` with a new driveId to the root of a drive when it is set up, and record its partition name, partition serial number, hardware serial number, model, format and size.
C2: A-PLACE-1 MUST recognise a drive when the marker's driveId and the partition serial number both match one known drive.
C3: When the marker is missing, A-PLACE-1 MUST recognise a drive whose partition serial number and hardware serial number both match one known drive, and write the marker again.
C4: When the marker matches but the partition serial number does not, A-PLACE-1 MUST raise a question of kind unsureDrive.
C5: When two connected drives carry the same driveId, A-PLACE-1 MUST use neither and raise a question.
C6: When the marker is missing and only one of the two serial numbers matches, or the hardware serial number is not reported, A-PLACE-1 MUST raise a question.
C7: A-PLACE-1 MUST NOT use the drive letter, the partition name or the size to recognise a drive.
C8: No component MUST write to a drive while a question about it is open.
C9: A-PLACE-1 MUST take over the new partition name and serial numbers when the user answers that it is the known drive.
V1: Exchanging the letters of two known drives changes no result.
