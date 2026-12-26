---
id: M-QUE-1
title: Question
status: active
version: 0.2.0
rev: 0
page: ARCH.2
slot: entities
order: 60
level: entity
realizes: [F-SAF-1, F-SAF-2]
hash: 7ff86bdf4c21
---

F1: questionId: guid · key
F2: kind: enum — twoVersions, editedAndDeleted, largeChange or unsureDrive
F3: path: string · optional — the file concerned
F4: raised: datetime
F5: stateA: string · optional — size and time on the source side when asked
F6: stateB: string · optional — size and time on the destination side when asked
F7: answer: enum · optional — first, second, both, delete, proceed or putBack
R1: link: → M-LNK-1 (0..1)
I1: There MUST be at most one open question for each link and path
<!-- file: prose.md -->
Something that waits for the user.
