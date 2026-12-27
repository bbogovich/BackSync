---
id: R-RUN-001
title: In the background
status: active
version: 0.4.34
rev: 4
page: REQ.RUN
slot: reqs
order: 80
source: [F-RUN-1.C1, F-RUN-1.AC1, F-RUN-1.AC4]
constrained_by: [A-UI-1, A-RUN-1, A-WIN-1, ADR-7]
design: [APP-1.W1, APP-1.W2, SCR-HOME-02.E1, SCR-HOME-02.I1, SCR-HOME-02.I2, SCR-SET-01.E1, SCR-SET-01.S3, SCR-SET-01.S4, SCR-SET-01.S5, SCR-SET-01.E4, SCR-HOME-01.S19, APP-1.W5]
hash: 7079eecd19fe
refs: [A-UI-1, R-CHK-002, R-RUN-004]
---

C1: The installed A-UI-1 MUST start with Windows for the current user, from the first installation on and unless this is switched off, without opening its window unless its own data is damaged or cannot be used.
C2: Closing or minimising the window MUST leave the app running with its icon beside the clock.
C3: A-UI-1 MUST end the app only by "Stop BackSync", when Windows ends the session or for an update or removal (R-RUN-004), and MUST let the current file finish or discard it.
C4: Starting BackSync a second time MUST show the window of the running one.
C5: With nothing to copy, BackSync MUST use less than 1% of the processor averaged over 10 minutes, full scans included, for 50,000 files on an internal disk.
C6: BackSync MUST put off copies larger than 100 MB while the laptop runs on battery below 20%, unless this is switched off or the user started the run; the other files of the run are copied, except in a checkpoint, which is put off as a whole (R-CHK-002.C6), and the link is run again when the laptop is plugged in, charged to 20% or the setting is switched off.
C7: BackSync MUST put the icon back when Windows restarts its taskbar.
C8: A-UI-1 MUST show whether Windows really starts it, and MUST NOT change what the user has switched off in the settings of Windows.
C9: BackSync MUST NOT let a start or an update switch starting with Windows on again.
C10: A BackSync that is not installed MUST NOT write what Windows starts, and A-UI-1 MUST tell the user when that leads to a program that is not there.
V1: After signing in, the icon is there and no window has opened.
