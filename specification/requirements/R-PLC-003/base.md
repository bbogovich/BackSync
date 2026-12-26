---
id: R-PLC-003
title: Noticing arrivals and departures
status: active
version: 0.2.0
rev: 0
page: REQ.PLC
slot: reqs
order: 30
source: [F-PLC-3.C1, F-PLC-3.AC1, F-PLC-3.AC2, F-PLC-3.AC3]
constrained_by: [A-PLACE-1, A-WIN-1]
design: [SCR-PLACE-01.S1, SCR-PLACE-01.S2, SCR-PLACE-01.S3, SCR-PLACE-01.S4]
requires: [R-PLC-001, R-PLC-002]
hash: d61bec8f668c
---

C1: A-WIN-1 MUST report the arrival and removal of partitions from Windows' device notices, and MUST also compare the list of partitions every 30 seconds, at start and after sleep.
C2: A-PLACE-1 MUST decide whether an arriving drive is known within 10 seconds of Windows offering its partition.
C3: A-PLACE-1 MUST probe a network place every 30 seconds, and at once when the network changes, by a connection attempt that ends after 2 seconds.
C4: A-PLACE-1 MUST access a network path only after a successful probe, on a thread that is not the interface's, and MUST report the place as away when an access takes longer than 20 seconds.
C5: A-PLACE-1 MUST report a drive locked by BitLocker as locked, and MUST recognise it after it is unlocked without being asked.
C6: A-PLACE-1 MUST report a refused sign-in and a connection refused by Windows' security settings as two different states.
C7: A-PLACE-1 MUST NOT change Windows security settings or store passwords.
C8: A run that loses a place MUST stop, and MUST NOT record any file of that place as deleted.
V1: Unplugging the network cable during a run leaves the baseline free of deletions.
<!-- file: TC-1.md -->
---
id: TC-1
title: Arrival with and without a notice
verifies: [C1, C2]
---

Given a known drive, when the fake layer sends an arrival notice, then the drive is present within 10 seconds of fake time.
When the notice is lost, then it is present after the next comparison, at most 30 seconds later.
<!-- file: TC-2.md -->
---
id: TC-2
title: An unreachable NAS
verifies: [C3, C4]
---

Given a probe that fails, then no file access is attempted and the place is away.
Given a file access that never returns, then the place is away after 20 seconds and other tasks go on.
<!-- file: TC-3.md -->
---
id: TC-3
title: Locked, refused and blocked
verifies: [C5, C6, C7]
---

Given each of the three conditions, then the state is locked, sign-in needed or blocked by Windows, and nothing is written to the system's settings or to the store.
When the locked drive becomes readable, then it is present.
<!-- file: TC-4.md -->
---
id: TC-4
title: Loss during a run
verifies: [C8]
---

Given 100 files to copy, when the place disappears after 40, then the run's result is stopped, 40 entries are in the baseline and none was removed.
<!-- file: prose.md -->
**Requirement.** Drives are noticed by Windows' own messages, with a regular look as a safety net. The NAS is probed gently, so that being away from home does not slow the computer.

For a drive letter mapped by other software there is no address to probe; there the access itself, with its time limit, is the test.

**Rationale.** File operations on an unreachable share can block for a long time, and messages can be missed during sleep.

**Verification.** Core tests with a fake Windows layer and clock; a manual test at home.
