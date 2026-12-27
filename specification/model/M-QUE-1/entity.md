---
id: M-QUE-1
title: Question
status: active
version: 0.4.20
rev: 3
page: ARCH.2
slot: entities
order: 60
level: entity
realizes: [F-SAF-1, F-SAF-2]
hash: 2bd55322bb96
refs: [M-LNK-1]
---

F1: questionId: guid · key
F2: kind: enum — twoVersions, editedAndDeleted, largeChange or unsureDrive
F3: path: string · optional — the file concerned
F4: raised: datetime
F5: stateA: string · optional — size and time on the source side when asked; empty when nothing is there
F6: stateB: string · optional — size and time on the destination side when asked; empty when nothing is there
F7: answer: enum · optional — first, second, both, delete, proceed or putBack
R1: link: → M-LNK-1 (0..1)
I1: There MUST be at most one open question for each link and path
I2: A question of kind unsureDrive MUST be worked out from the drives that are connected, and not stored
I3: A question of kind largeChange MUST be worked out from the folders and M-LNK-1.F9, and neither it nor its answer is stored
I4: A question of kind twoVersions or editedAndDeleted MUST get a new questionId and lose its answer when a state changes, and MUST be removed once it is answered and carried out, or withdrawn
