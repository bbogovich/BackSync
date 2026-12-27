---
title: "Features: Places and drives"
def_version: 0.4.2
status: draft
updated: 2026-12-27
page_id: FEAT.PLC
---

# Features: Places and drives

### F-PLC-1 — Choose any folder as a place

**Problem.** The files live in three kinds of places: the laptop, the NAS and external drives. Windows describes each one differently, and two of the three come and go.

**Change.** The user picks folders by browsing, gives them a name such as "Photos on the NAS", and never needs to think about the address again. The NAS counts as a real source: some folders exist only there and still need a backup.

**F-PLC-1.UC-1 — Add a folder to work with**

**Actor:** the user.

**Precondition:** the folder can be reached now.

**Goal:** use a folder in a task.

**Outcome:** the folder is known by a friendly name and is recognised again later.

| | Statement |
|---|---|
| G1 | The user can pick any two folders to work with, wherever they are, without knowing about paths or drive letters. |
| C1 | A place is a folder on the computer, on the network drive (NAS), or on an external USB drive. |
| C2 | Any kind of place can be a source or a destination, so a NAS folder can be backed up to a USB drive without a copy on the laptop. |
| C3 | Every place has a friendly name that is used everywhere instead of its path. |
| AC1 | A folder on an internal drive, a folder on a network share and a folder on a USB drive can each be chosen on either side of a task (UC-1). |
| AC2 | A NAS folder chosen through a mapped drive letter keeps working when that letter changes (UC-1). |
| AC3 | A folder that cannot be written to, or that BackSync cannot use, is refused at once with the reason and what to do (UC-1). |
| AC4 | A place on a NAS works whether it is reached as a normal network share or through the NAS maker's own drive-mapping software (UC-1). |
| N1 | The user addresses the NAS by its network path (SRC-3), so its drive letter does not matter. The letters that vary are those of the USB drives (F-PLC-2). |

### F-PLC-2 — Recognise external drives whatever their letter

**Requires:** F-PLC-1

**Problem.** Windows gives drive letters in the order drives are connected. A backup task that says "E:" may one day write to, or erase from, the wrong drive.

**Change.** BackSync knows each drive the way a person knows a book: by what it is, not by the shelf it stands on. The partition name and the serial number asked for in the request are both kept; a marker on the drive is added because some USB cases report no serial number of their own.

**F-PLC-2.UC-1 — Plug drives in, in any order**

**Actor:** the user.

**Precondition:** two drives have been set up.

**Goal:** connect either or both without thinking about letters.

**Outcome:** each drive receives only its own files.

**F-PLC-2.UC-2 — Answer a question about an unfamiliar drive**

**Actor:** the user.

**Precondition:** a drive resembles a known one but does not match it fully.

**Goal:** say whether it is the known drive, a replacement or something else.

**Outcome:** the drive is known from now on, or left alone.

| | Statement |
|---|---|
| G1 | The right drive is always used, regardless of the port, the order of connection or the drive letter. |
| C1 | A drive is recognised by an identity made of a hidden marker BackSync writes on it, the partition's serial number and the drive's hardware serial number. |
| C2 | The partition name is recorded and shown so that a person can tell drives apart, but a name alone never identifies a drive. |
| C3 | When the identity is doubtful, BackSync asks and copies nothing until it is answered. |
| AC1 | Two known drives connected in either order, with swapped letters, are each matched to their own tasks (UC-1). |
| AC2 | A different drive that has the same partition name and the same letter as a known drive is never written to (UC-1). |
| AC3 | Renaming the partition of a known drive does not stop it being recognised (UC-1). |
| AC4 | A drive that was erased by formatting, or replaced, is not used silently: the user is asked what it is when it still resembles a known drive, and it is otherwise left unused (UC-2). |
| AC5 | A sector-by-sector copy connected together with its original is not used until the user has answered (UC-2). |
| N1 | A sector-by-sector copy of a known drive, connected without the original, carries its marker and partition serial number and is taken for it. |

### F-PLC-3 — Notice when a drive or the NAS comes and goes

**Requires:** F-PLC-2

**Problem.** The laptop travels; the NAS and the drives do not. Tools that treat a missing drive as a fault either nag or, worse, treat it as an empty folder.

**Change.** "Away" is an ordinary state. BackSync waits, remembers, and starts by itself when the place is back.

**F-PLC-3.UC-1 — Connect a drive and let it work**

**Actor:** the user.

**Precondition:** the drive belongs to an automatic task.

**Goal:** bring the drive up to date by plugging it in.

**Outcome:** the drive is up to date and BackSync says so.

**F-PLC-3.UC-2 — Unplug a drive safely**

**Actor:** the user.

**Precondition:** the drive is connected.

**Goal:** take the drive away without harming it.

**Outcome:** the drive is released and the remaining work is remembered.

| | Statement |
|---|---|
| G1 | Being disconnected is normal, not an error, and coming back needs no action. |
| C1 | BackSync notices by itself when a known drive is connected and when the NAS can be reached. |
| C2 | Work that involves a missing place waits; other work goes on. |
| C3 | BackSync says when a drive can be unplugged safely and finishes its work first when asked. |
| AC1 | Within 10 seconds of a known drive becoming available in Windows, its automatic tasks start and the window shows it; when a drive that was away is up to date again, BackSync says so beside the clock (UC-1). |
| AC2 | Leaving the home network changes the NAS to "away", with no error message and no slow-down of the computer (UC-1). |
| AC3 | A missing place is never read as an empty folder: nothing is deleted anywhere because a drive or the NAS is absent (UC-1). |
| AC4 | After the user asks to unplug, BackSync starts no new file on the drive, finishes the current one or gives it up after 10 seconds, lets go of the drive, and says it can be removed only when Windows has confirmed it (UC-2). |
| AC5 | Pulling a drive out in the middle of copying leaves no damaged file under its real name, and work resumes next time (UC-1). |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.2 | 2026-12-27 | audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added; audit (#35): a sector-by-sector copy is told from its original only when both are connected, as built |
| 0.4.0 | 2026-12-25 | NAS by network path; every order of attachment tested (#33) |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.0 | 2026-12-25 | NAS by network path; every order of attachment tested (#33) |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
