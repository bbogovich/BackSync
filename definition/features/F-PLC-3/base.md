---
id: F-PLC-3
title: Notice when a drive or the NAS comes and goes
status: active
version: 0.2.0
rev: 0
page: FEAT.PLC
slot: features
order: 30
requires: [F-PLC-2]
source: [SRC-1]
hash: 1633a18440db
---

G1: Being disconnected is normal, not an error, and coming back needs no action.
C1: BackSync notices by itself when a known drive is connected and when the NAS can be reached.
C2: Work that involves a missing place waits; other work goes on.
C3: BackSync says when a drive can be unplugged safely and finishes its work first when asked.
AC1: Within 10 seconds of a known drive becoming available in Windows, its automatic tasks start and the user is told (UC-1).
AC2: Leaving the home network changes the NAS to "away", with no error message and no slow-down of the computer (UC-1).
AC3: A missing place is never read as an empty folder: nothing is deleted anywhere because a drive or the NAS is absent (UC-1).
AC4: After the user asks to unplug, BackSync finishes the current file, lets go of the drive and says it can be removed (UC-2).
AC5: Pulling a drive out in the middle of copying leaves no damaged file under its real name, and work resumes next time (UC-1).
<!-- file: prose.md -->
**Problem.** The laptop travels; the NAS and the drives do not. Tools that treat a missing drive as a fault either nag or, worse, treat it as an empty folder.

**Change.** "Away" is an ordinary state. BackSync waits, remembers, and starts by itself when the place is back.
<!-- file: usecases/UC-1.md -->
---
id: UC-1
title: Connect a drive and let it work
---

**Actor:** the user.

**Precondition:** the drive belongs to an automatic task.

**Goal:** bring the drive up to date by plugging it in.

**Outcome:** the drive is up to date and BackSync says so.
<!-- file: usecases/UC-2.md -->
---
id: UC-2
title: Unplug a drive safely
---

**Actor:** the user.

**Precondition:** the drive is connected.

**Goal:** take the drive away without harming it.

**Outcome:** the drive is released and the remaining work is remembered.
