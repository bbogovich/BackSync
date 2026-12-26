---
id: R-PLC-004
title: Unplugging safely
status: active
version: 0.2.0
rev: 0
page: REQ.PLC
slot: reqs
order: 40
source: [F-PLC-3.C3, F-PLC-3.AC4]
constrained_by: [A-PLACE-1, A-RUN-1, A-WIN-1]
design: [SCR-HOME-02.E2, SCR-PLACE-01.E3, UXR-GEN-004]
requires: [R-PLC-003]
hash: 0b79ab2ed366
---

C1: When the user asks to unplug a drive, A-RUN-1 MUST start no new file on it, let the current file finish or discard it after 10 seconds, and stop its runs.
C2: A-WIN-1 MUST then close every handle on the drive and ask Windows to eject it.
C3: A-UI-1 MUST say that the drive can be unplugged only after Windows has confirmed it, and MUST otherwise say that another program is using it.
C4: A-WIN-1 MUST close its handles on a drive when Windows announces its removal through "Safely remove".
C5: A-RUN-1 MUST NOT start work on an ejected drive until it has arrived again.
V1: "Safely remove" in Windows is not refused because of BackSync.
