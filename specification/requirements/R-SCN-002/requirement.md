---
id: R-SCN-002
title: When to look again
status: active
version: 0.4.22
rev: 1
page: REQ.SCN
slot: reqs
order: 60
source: [F-RUN-1.C2, F-RUN-1.AC2, F-RUN-1.AC4, F-MIR-1.AC3, F-RUN-3.C2]
constrained_by: [A-SCAN-1, A-RUN-1]
requires: [R-SCN-001, R-PLC-003]
hash: d3575d061370
refs: [A-RUN-1, A-SCAN-1]
---

C1: A-SCAN-1 MUST watch each present folder of an automatic task whose changes matter: the original of a backup, and both folders of a "same" task.
C2: A-RUN-1 MUST handle a hinted path once its size and time have been unchanged for 5 seconds.
C3: A-RUN-1 MUST run a full scan of a link when it is created, when one of its places arrives, when BackSync starts, after sleep, and after a watcher reports an error or lost notices.
C4: A-RUN-1 MUST run a full scan of a link with a network place 15 minutes after the start of the last one, or after ten times the duration of the last scan when that is longer.
C5: A-RUN-1 MUST run a full scan of every other link 6 hours after the start of the last one.
C6: A-SCAN-1 MUST start a watcher again that has stopped, after the full scan has begun.
C7: While other hinted paths of a link are still changing, A-RUN-1 MUST wait for them no longer than 30 seconds after the first one has come to rest.
C8: A hint MUST NOT lead to a run when the file is as the link's last run left it, when its name is one that scans leave out, or when only the time of a folder has changed.
C9: After a watcher was lost within a minute of its start, and after a run that an error ended, A-RUN-1 MUST wait 1 minute before the next full scan, and 1 minute longer for each time in a row, up to 15.
C10: A folder that cannot be watched, and a drive whose removal Windows does not announce to BackSync, MUST be covered by full scans alone.
C11: A paused task MUST NOT be watched, and its links MUST get a full scan when the pause ends.
C12: A run that the user stopped MUST NOT be repeated before the next regular full scan, unless a new change is hinted.
V1: With all notices suppressed, every change still arrives after the next full scan.
