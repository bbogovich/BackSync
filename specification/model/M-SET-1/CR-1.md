---
id: M-SET-1.CR-1
target: M-SET-1
kind: revision
version: 0.4.33
date: 2026-12-27
issue: "#30"
summary: "as built (#30): files to leave out and what happens when the list changes, the copy of the settings on each backup drive, loading it on a new computer, about and report"
from: 46b0a06f4b38
to: bf0cead18593
---

## Clauses

@ meta.realizes
- [F-RUN-1, F-RUN-2]
+ [F-RUN-1, F-RUN-2, F-SAF-3, F-RST-1]
@ F4 insert after F3
+ keepDays: integer — suggested for new tasks (M-TSK-1.F6); 30 to begin with
@ F5 insert after F4
+ leaveOutTemporary: boolean — whether temporary and system files are left out; true to begin with
@ F6 insert after F5
+ leaveOutNames: string[] — the user's own names to leave out, at most 200 (R-SCN-001.C10)
@ F7 insert after F6
+ computerId: guid · optional — tells the copy of this computer from those of others on a drive (R-DAT-001.C9); made when it is first needed

## Files

(none)
