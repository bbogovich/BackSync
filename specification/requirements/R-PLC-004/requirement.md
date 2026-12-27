---
id: R-PLC-004
title: Unplugging safely
status: active
version: 0.4.22
rev: 2
page: REQ.PLC
slot: reqs
order: 40
source: [F-PLC-3.C3, F-PLC-3.AC4]
constrained_by: [A-PLACE-1, A-RUN-1, A-WIN-1]
design: [SCR-HOME-02.E2, SCR-PLACE-01.E3, UXR-GEN-004]
requires: [R-PLC-003]
hash: 0689d063c4f5
refs: [A-RUN-1, A-UI-1, A-WIN-1]
---

C1: When the user asks to unplug a drive, A-RUN-1 MUST start no new file on it, let the current file finish or discard it after 10 seconds, and stop its runs.
C2: A-WIN-1 MUST then close every handle on the drive and ask Windows to eject it.
C3: A-UI-1 MUST say that the drive can be unplugged only after Windows has confirmed it, and MUST otherwise say that another program is using it.
C4: A-WIN-1 MUST close its handles on a drive when Windows announces its removal through "Safely remove".
C5: A-RUN-1 MUST NOT start work on an ejected drive until it has arrived again.
C6: When Windows announces the removal of a drive, A-RUN-1 MUST give up the current file at once, and A-WIN-1 MUST answer Windows within 5 seconds.
C7: Unplugging MUST cover every partition on the same device.
C8: BackSync MUST use a drive again when its release was refused or failed, when the announced removal is cancelled, and when the drive is still there 30 seconds after the announcement.
C9: While no work uses a drive and no folder of an automatic task is watched on it, BackSync MUST NOT keep a handle on it, and while Windows is asked to eject it, no look at the places may read from it.
C10: When the work on the drive has not ended 10 seconds after the current file was given up, BackSync MUST NOT ask Windows, and MUST report the drive as still in use.
V1: "Safely remove" in Windows is not refused because of BackSync.
