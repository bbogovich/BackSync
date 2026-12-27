---
id: R-RUN-001
title: In the background
status: active
version: 0.4.27
rev: 3
page: REQ.RUN
slot: reqs
order: 80
source: [F-RUN-1.C1, F-RUN-1.AC1, F-RUN-1.AC4]
constrained_by: [A-UI-1, A-RUN-1, ADR-7]
design: [APP-1.W1, APP-1.W2, SCR-HOME-02.E1, SCR-HOME-02.I1, SCR-HOME-02.I2, SCR-SET-01.E1, SCR-SET-01.E4]
hash: a6f4b5e8e4f1
refs: [A-UI-1, R-CHK-002]
---

C1: A-UI-1 MUST start with Windows for the current user unless this is switched off, without opening its window.
C2: Closing or minimising the window MUST leave the app running with its icon beside the clock.
C3: A-UI-1 MUST end the app only by "Stop BackSync" or when Windows ends the session, and MUST let the current file finish or discard it.
C4: Starting BackSync a second time MUST show the window of the running one.
C5: With nothing to copy, BackSync MUST use less than 1% of the processor averaged over 10 minutes, full scans included, for 50,000 files on an internal disk.
C6: BackSync MUST put off copies larger than 100 MB while the laptop runs on battery below 20%, unless this is switched off or the user started the run; the other files of the run are copied, except in a checkpoint, which is put off as a whole (R-CHK-002.C6), and the link is run again when the laptop is plugged in, charged to 20% or the setting is switched off.
C7: BackSync MUST put the icon back when Windows restarts its taskbar.
V1: After signing in, the icon is there and no window has opened.
