---
id: F-PLC-3
title: Notice when a drive or the NAS comes and goes
status: active
version: 0.4.2
rev: 1
page: FEAT.PLC
slot: features
order: 30
requires: [F-PLC-2]
source: [SRC-1]
hash: 1f7eec1c9340
refs: [UC-1, UC-2]
---

G1: Being disconnected is normal, not an error, and coming back needs no action.
C1: BackSync notices by itself when a known drive is connected and when the NAS can be reached.
C2: Work that involves a missing place waits; other work goes on.
C3: BackSync says when a drive can be unplugged safely and finishes its work first when asked.
AC1: Within 10 seconds of a known drive becoming available in Windows, its automatic tasks start and the window shows it; when a drive that was away is up to date again, BackSync says so beside the clock (UC-1).
AC2: Leaving the home network changes the NAS to "away", with no error message and no slow-down of the computer (UC-1).
AC3: A missing place is never read as an empty folder: nothing is deleted anywhere because a drive or the NAS is absent (UC-1).
AC4: After the user asks to unplug, BackSync starts no new file on the drive, finishes the current one or gives it up after 10 seconds, lets go of the drive, and says it can be removed only when Windows has confirmed it (UC-2).
AC5: Pulling a drive out in the middle of copying leaves no damaged file under its real name, and work resumes next time (UC-1).
