---
id: M-PLC-1
title: Place
status: active
version: 0.4.4
rev: 1
page: ARCH.2
slot: entities
order: 10
level: entity
realizes: [F-PLC-1]
hash: 9634054897ed
refs: [M-DRV-1]
---

F1: placeId: guid · key — also stored in the place's marker
F2: name: string — the friendly name
F3: kind: enum — computer, network or drive
F4: location: string — a path for computer and network; for a drive, the path below its root
F5: lastSeen: datetime · optional — when it was last present
F6: hasMarker: bool — false for an original that cannot be written to
R1: drive: → M-DRV-1 (0..1) — for kind drive
I1: A location MUST NOT contain a drive letter when kind is drive
I2: A location on a mapped drive letter MUST be stored as the network address when Windows can name it
