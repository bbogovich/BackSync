---
id: R-RUN-002
title: What runs and when
status: active
version: 0.4.23
rev: 1
page: REQ.RUN
slot: reqs
order: 90
source: [F-RUN-2.C1, F-RUN-2.C2, F-RUN-2.AC1, F-RUN-3.C1, F-RUN-3.C3, F-RUN-3.AC1, F-RUN-3.AC2, F-RUN-3.AC4, F-PLC-3.C2]
constrained_by: [A-RUN-1]
design: [DLG-SETUP-03.E1, SCR-TASK-01.E3, SCR-HOME-01.E4, SCR-HOME-01.E6, SCR-HOME-01.S3, SCR-HOME-01.S5]
requires: [R-SCN-002, R-SYN-003, R-BAK-001]
hash: b3e1115001a2
refs: [A-RUN-1, A-SCAN-1, R-BAK-001, R-CPY-001, R-PLC-004, R-SAF-002, R-SYN-002]
---

C1: A-RUN-1 MUST start automatic links by itself, and links on request only when the user asks; repeating the rest of a run for files that were in use (R-CPY-001.C4) counts as asked.
C2: When several links are waiting, A-RUN-1 MUST run "same" links first, then backups, then checkpoints.
C3: A-RUN-1 MUST NOT run two links at the same time that share a drive or a network place, nor two of one task, nor two of which one writes a folder that the other uses; it MAY run others together.
C4: A-RUN-1 MUST start the first full scan within 10 seconds of a place's arrival.
C5: A run started by the user MUST go before waiting automatic ones, without interrupting a run in progress; when the user starts several tasks together, no automatic run comes between them.
C6: "Pause everything", and a pause of one task, MUST each hold automatic starts until it is ended, also over a restart; a run in progress is finished, and runs the user starts go on. A-RUN-1 MUST remind the user of "Pause everything" once, after 24 hours.
C7: A-RUN-1 MUST report progress at least once a second, with files and bytes done and to do.
C8: A-RUN-1 MUST keep the computer from going to sleep by itself during a run when it is on mains power.
C9: A-RUN-1 MUST NOT answer or skip a question: a link whose first match waits for the user (R-BAK-001.C7, R-SYN-002) starts only by the answer or by the user, and a link held for a large change (R-SAF-002) runs again only when A-SCAN-1 finds it due, and is held again.
C10: A-RUN-1 MUST NOT start a run on a drive that is being released or was released to be unplugged (R-PLC-004), nor on a place that is away; the link is due again when the place is back.
C11: A-RUN-1 MUST wait 2 seconds after a link becomes due, so that places which arrive together are run in the order of C2, and 10 seconds after a run that could not start; such a run holds up no other.
C12: Removing a task MUST stop its run and remove what BackSync remembers of it, and MUST NOT change, move or remove a file of the user, a marker or a set-aside file on either side.
V1: After a trip the backup drive holds the versions that the "same" run produced.
