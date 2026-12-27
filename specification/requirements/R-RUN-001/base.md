---
id: R-RUN-001
title: In the background
status: active
version: 0.2.0
rev: 0
page: REQ.RUN
slot: reqs
order: 80
source: [F-RUN-1.C1, F-RUN-1.AC1, F-RUN-1.AC4]
constrained_by: [A-UI-1, A-RUN-1, ADR-7]
design: [APP-1.W1, APP-1.W2, SCR-HOME-02.E1, SCR-HOME-02.I1, SCR-HOME-02.I2, SCR-SET-01.E1, SCR-SET-01.E4]
hash: 389a6e69f941
---

C1: A-UI-1 MUST start with Windows for the current user unless this is switched off, without opening its window.
C2: Closing or minimising the window MUST leave the app running with its icon beside the clock.
C3: A-UI-1 MUST end the app only by "Stop BackSync" or when Windows ends the session, and MUST let the current file finish or discard it.
C4: Starting BackSync a second time MUST show the window of the running one.
C5: With nothing to copy, BackSync MUST use less than 1% of the processor averaged over 10 minutes, full scans included, for 50,000 files on an internal disk.
C6: BackSync MUST put off copies larger than 100 MB while the laptop runs on battery below 20%, unless this is switched off or the user started the run.
C7: BackSync MUST put the icon back when Windows restarts its taskbar.
V1: After signing in, the icon is there and no window has opened.
<!-- file: TC-1.md -->
---
id: TC-1
title: Battery
verifies: [C6]
---

Given 15% on battery, then a 200 MB file waits and a 1 MB file is copied; when plugged in, then the large file follows. A run started by hand copies both.
<!-- file: TC-M1.md -->
---
id: TC-M1
title: A day beside the clock
verifies: [C1, C2, C3, C4, C5, C7]
---

On Windows 11: sign in, close the window, start the app again, restart Explorer, stop the app from the menu during a copy. Measure the processor use over 10 quiet minutes.
<!-- file: prose.md -->
**Requirement.** The app is there from sign-in to sign-out and is not in the way.

**Rationale.** A user who closes a window does not mean to end the protection.

**Verification.** Core tests for the battery rule; the rest by hand on Windows, with a measurement.
