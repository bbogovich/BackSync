---
id: R-PLC-003
title: Noticing arrivals and departures
status: active
version: 0.4.11
rev: 1
page: REQ.PLC
slot: reqs
order: 30
source: [F-PLC-3.C1, F-PLC-3.AC1, F-PLC-3.AC2, F-PLC-3.AC3]
constrained_by: [A-PLACE-1, A-WIN-1]
design: [SCR-PLACE-01.S1, SCR-PLACE-01.S2, SCR-PLACE-01.S3, SCR-PLACE-01.S4]
requires: [R-PLC-001, R-PLC-002]
hash: 8cc79726447f
refs: [A-PLACE-1, A-WIN-1]
pins: [specification@0.4.24]
---

C1: A-WIN-1 MUST report the arrival and removal of partitions from Windows' device notices, and MUST also compare the list of letters with a partition behind them every 30 seconds, at start and after sleep.
C2: A-PLACE-1 MUST decide whether an arriving drive is known within 10 seconds of Windows offering its partition.
C3: A-PLACE-1 MUST probe a network place every 30 seconds, and at once when the network changes, by a connection attempt to the port of file sharing (445) that ends after 2 seconds and sends nothing.
C4: A-PLACE-1 MUST access a network path only after a successful probe, unless it is a mapped letter without an address, on a thread that is not the interface's, and MUST report the place as away when an access takes longer than 20 seconds. While such an access has not returned, it MUST NOT start another one to the same computer.
C5: A-PLACE-1 MUST report a drive locked by BitLocker as locked, and MUST recognise it after it is unlocked without being asked. A locked drive is known by its hardware serial number only.
C6: A-PLACE-1 MUST report a refused sign-in and a connection refused by Windows' security settings as two different states. Through a mapped letter without an address both are reported as away.
C7: A-PLACE-1 MUST NOT change Windows security settings or store passwords.
C8: A run that loses a place MUST stop, and MUST NOT record any file of that place as deleted.
C9: While nothing has changed, the regular look of A-PLACE-1 MUST NOT read from an external drive that is neither locked nor unreadable, and MUST only probe a network place that is present and has an address, so that sleeping disks stay asleep.
C10: After a notice of Windows, A-PLACE-1 MUST look at once and again 3 seconds later, because the partition may not be ready at the notice.
C11: A-PLACE-1 MUST keep when a place was last seen, also when it goes away.
V1: Unplugging the network cable during a run leaves the baseline free of deletions.
