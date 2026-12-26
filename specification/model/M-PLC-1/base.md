---
id: M-PLC-1
title: Place
status: active
version: 0.2.0
rev: 0
page: ARCH.2
slot: entities
order: 10
level: entity
realizes: [F-PLC-1]
hash: 3114976ec534
---

F1: placeId: guid · key — also stored in the place's marker
F2: name: string — the friendly name
F3: kind: enum — computer, network or drive
F4: location: string — a path for computer and network; for a drive, the path below its root
F5: lastSeen: datetime · optional — when it was last present
R1: drive: → M-DRV-1 (0..1) — for kind drive
I1: A location MUST NOT contain a drive letter when kind is drive
I2: A location on a mapped drive letter MUST be stored as the network address when Windows can name it
<!-- file: prose.md -->
A folder with an identity. The marker is the file `.backsync/place.json` in the folder.
