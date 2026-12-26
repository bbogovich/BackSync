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
<!-- file: TC-1.md -->
---
id: TC-1
title: Order of steps
verifies: [C1, C2, C3, C5]
---

Given a run that is copying, when unplugging is asked for, then the calls are: stop, close handles, eject; and the message follows the confirmation.
Given a refused eject, then the message says that another program uses the drive.
After an eject, no run starts until an arrival.
<!-- file: TC-M1.md -->
---
id: TC-M1
title: Safely remove in Windows
verifies: [C4]
---

With a two-way task on a USB drive and nothing being copied, use "Safely remove" in Windows. The drive is released at the first try.
<!-- file: prose.md -->
**Requirement.** Asking for a drive back works from BackSync and from Windows.

**Rationale.** A folder watcher holds the drive open. Windows announces a removal so that programs can let go; an app that ignores this blocks the user.

**Verification.** Core tests for the order of steps, and a manual test with a real drive.
