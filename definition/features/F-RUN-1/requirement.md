---
id: F-RUN-1
title: Work quietly in the background
status: active
version: 0.4.2
rev: 1
page: FEAT.RUN
slot: features
order: 100
requires: [F-PLC-3]
source: [SRC-1]
hash: 28643b92d732
refs: [UC-1]
---

G1: Protection goes on without the user thinking about it.
C1: BackSync starts with Windows and lives beside the clock.
C2: Automatic tasks react to changes on both sides while everything is connected.
C3: It speaks up only when it needs an answer, when something is wrong, or when a drive is finished.
C4: While the battery is low, large copies that nobody asked for wait, unless the user has switched this off.
AC1: Closing the window leaves BackSync working; ending it completely is a separate, explicit choice (UC-1).
AC2: A file saved once on the laptop reaches a connected destination within one minute when comparing the two folders takes no more than 30 seconds and no larger work is ahead of it (UC-1).
AC3: The icon beside the clock shows whether all is well, work is going on, or an answer is needed (UC-1).
AC4: With nothing to copy, BackSync uses less than 1% of the processor, averaged over 10 minutes with full comparisons included, for 50,000 files on an internal disk (UC-1).
AC5: On battery below 20%, a copy larger than 100 MB waits until the laptop is plugged in or charged; the other files are copied (UC-1).
