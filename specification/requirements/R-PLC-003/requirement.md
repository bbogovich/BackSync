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
