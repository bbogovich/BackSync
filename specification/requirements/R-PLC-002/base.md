---
id: R-PLC-002
title: Recognising a drive
status: active
version: 0.2.0
rev: 0
page: REQ.PLC
slot: reqs
order: 20
source: [F-PLC-2.C1, F-PLC-2.C3, F-PLC-2.AC1, F-PLC-2.AC2, F-PLC-2.AC3, F-PLC-2.AC4]
constrained_by: [A-PLACE-1, M-DRV-1, ADR-4]
design: [DLG-PLACE-01.E4, DLG-PLACE-01.S2, DLG-PLACE-01.S3]
requires: [R-PLC-001]
hash: 2234bfce09b1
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
<!-- file: TC-1.md -->
---
id: TC-1
title: The table
verifies: [C2, C3, C4, C6]
---

Each row of the table is one case with a made-up drive; the result is as stated.
<!-- file: TC-2.md -->
---
id: TC-2
title: Letters, names and twins
verifies: [C5, C7]
---

Given two known drives whose letters are exchanged and whose partition names are both BACKUP, then each is recognised as itself.
Given two connected drives with the same driveId, then neither is present and one question is open.
<!-- file: TC-3.md -->
---
id: TC-3
title: Setting up and answering
verifies: [C1, C8, C9]
---

Given a new drive, when it is set up, then the marker exists and all six properties are stored.
Given an open question, when a run is due, then nothing is written to the drive.
When the answer is "the known drive", then the new serial number is stored and the drive is present.
<!-- file: TC-M1.md -->
---
id: TC-M1
title: Two real USB drives
verifies: [C2, C3]
---

On Windows, connect two drives set up in BackSync in both orders and on different ports, then delete the marker of one. Both are recognised every time. Note whether each USB case reports a hardware serial number.
<!-- file: prose.md -->
**Requirement.** The marker says who the drive is, and the serial number confirms it. If they disagree, or if there is only half the evidence, BackSync asks.

| Marker | Partition serial | Hardware serial | Result |
|---|---|---|---|
| matches | matches | any | recognised |
| missing | matches | matches | recognised, marker renewed |
| missing | matches | differs or not reported | ask |
| missing | differs | matches | ask |
| matches | differs | any | ask |
| on two drives at once | any | any | use neither, ask |
| missing | differs | differs | unknown, left alone |

**Rationale.** Writing to the wrong drive is the worst mistake this app can make; a question once in a year is cheap.

**Verification.** A table-driven test covers every row; a manual test uses two real drives.
