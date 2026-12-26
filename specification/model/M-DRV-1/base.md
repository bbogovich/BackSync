---
id: M-DRV-1
title: Drive
status: active
version: 0.2.0
rev: 0
page: ARCH.2
slot: entities
order: 20
level: entity
realizes: [F-PLC-2]
hash: 08b0a35e88c8
---

F1: driveId: guid · key — also stored in the drive's marker
F2: name: string — the friendly name
F3: partitionName: string — the Windows label when last seen; for people
F4: partitionSerial: string — the serial number of the file system
F5: hardwareSerial: string · optional — as reported by the drive or its case
F6: model: string · optional — as reported by the drive or its case
F7: format: string — NTFS, exFAT or FAT32
F8: size: integer — bytes
F9: offSite: boolean — kept somewhere else
F10: lastLetter: string · optional — shown as a hint only
I1: partitionName and lastLetter MUST NOT take part in recognition
<!-- file: prose.md -->
The marker is the file `.backsync-drive/drive.json` in the drive's root.
