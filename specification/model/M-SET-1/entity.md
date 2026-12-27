---
id: M-SET-1
title: Settings
status: active
version: 0.4.33
rev: 1
page: ARCH.2
slot: entities
order: 85
level: entity
realizes: [F-RUN-1, F-RUN-2, F-SAF-3, F-RST-1]
reverse_engineered: true
hash: bf0cead18593
refs: [M-TSK-1, R-DAT-001, R-SCN-001]
---

F1: pausedSince: datetime · optional — since when "Pause everything" holds back automatic runs; empty when it does not
F2: pauseReminded: boolean — whether the user was reminded of this pause
F3: easyOnBattery: boolean — whether large copies wait while the battery is low; true to begin with
F4: keepDays: integer — suggested for new tasks (M-TSK-1.F6); 30 to begin with
F5: leaveOutTemporary: boolean — whether temporary and system files are left out; true to begin with
F6: leaveOutNames: string[] — the user's own names to leave out, at most 200 (R-SCN-001.C10)
F7: computerId: guid · optional — tells the copy of this computer from those of others on a drive (R-DAT-001.C9); made when it is first needed
I1: There MUST be exactly one record, made with the store
