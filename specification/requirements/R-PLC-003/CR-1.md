---
id: R-PLC-003.CR-1
target: R-PLC-003
kind: correction
version: 0.4.11
date: 2026-12-26
issue: "#11"
summary: "as built (#11): how arrivals and departures are noticed, the states of a place, and the window Drives and places"
from: d61bec8f668c
to: 8cc79726447f
---

## Clauses

@ C1 edit
~ A-WIN-1 MUST report the arrival and removal of partitions from Windows' device notices, and MUST also compare the list of [-partitions-]{+letters with a partition behind them+} every 30 seconds, at start and after sleep.
@ C3 edit
~ A-PLACE-1 MUST probe a network place every 30 seconds, and at once when the network changes, by a connection attempt {+to the port of file sharing (445) +}that ends after 2 [-seconds.-]{+seconds and sends nothing.+}
@ C4 edit
~ A-PLACE-1 MUST access a network path only after a successful probe,{+ unless it is a mapped letter without an address,+} on a thread that is not the interface's, and MUST report the place as away when an access takes longer than 20 seconds.{+ While such an access has not returned, it MUST NOT start another one to the same computer.+}
@ C5 edit
~ A-PLACE-1 MUST report a drive locked by BitLocker as locked, and MUST recognise it after it is unlocked without being asked.{+ A locked drive is known by its hardware serial number only.+}
@ C6 edit
~ A-PLACE-1 MUST report a refused sign-in and a connection refused by Windows' security settings as two different states.{+ Through a mapped letter without an address both are reported as away.+}
@ C9 insert after C8
+ While nothing has changed, the regular look of A-PLACE-1 MUST NOT read from an external drive that is neither locked nor unreadable, and MUST only probe a network place that is present and has an address, so that sleeping disks stay asleep.
@ C10 insert after C9
+ After a notice of Windows, A-PLACE-1 MUST look at once and again 3 seconds later, because the partition may not be ready at the notice.
@ C11 insert after C10
+ A-PLACE-1 MUST keep when a place was last seen, also when it goes away.

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -3,3 +3,3 @@
 title: Arrival with and without a notice
-verifies: [C1, C2]
+verifies: [C1, C2, C10, C11]
 ---
@@ -8 +8,3 @@
 When the notice is lost, then it is present after the next comparison, at most 30 seconds later.
+When the partition is not ready at the notice, then it is present 3 seconds later.
+When the drive is removed, then the place is away, and the time it was last seen is kept.
--- a/TC-2.md
+++ b/TC-2.md
@@ -3,3 +3,3 @@
 title: An unreachable NAS
-verifies: [C3, C4]
+verifies: [C3, C4, C9]
 ---
@@ -8 +8,2 @@
 Given a file access that never returns, then the place is away after 20 seconds and other tasks go on.
+Given a NAS that is present and answers the probe, when 30 seconds pass, then its folder is not opened again.
--- a/prose.md
+++ b/prose.md
@@ -4,2 +4,8 @@
 
+The regular look compares only which letters exist, which wakes no disk. Its price: a memory card put into a reader whose letter is always there is noticed by the notice only.
+
+A drive whose case reports no hardware serial number cannot be told apart while it is locked. It is shown as away until it is unlocked.
+
+C9 is about the regular look. The hourly look for the status (R-HLT-001) still reads the folders.
+
 **Rationale.** File operations on an unreachable share can block for a long time, and messages can be missed during sleep.
```
