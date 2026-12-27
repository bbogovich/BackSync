---
title: "Requirements: Places and drives"
spec_version: 0.4.24
status: draft
updated: 2026-12-27
page_id: REQ.PLC
---

# Requirements: Places and drives

### R-PLC-001 — Places and their markers

**Requirement.** A place is a folder with an identity of its own. BackSync puts a small hidden marker into it and later believes that it has found the folder only when the marker is there.

**Rationale.** An empty mount point, a different NAS at a hotel or a newly formatted drive can all answer under the old address. Without a marker they would look like a folder whose files were deleted.

A folder copied by hand in Explorer takes its marker along. Two folders would then claim to be the same place, so the copy is refused while the first is there. When the first is gone, the folder was moved, and the place follows it.

**Verification.** Core tests use made-up places; a manual test covers the real NAS.

| | Statement |
|---|---|
| C1 | A-PLACE-1 MUST accept as a place any folder on an internal partition, on a network share, on a drive letter mapped by another program, and on an external drive. |
| C2 | A-PLACE-1 MUST write `.backsync/place.json` with a new placeId, in a hidden folder, into each chosen folder that has none, and MUST reuse an existing one. |
| C3 | A-PLACE-1 MUST store the network address instead of the letter when Windows can name the address behind a mapped letter. |
| C4 | A-PLACE-1 MUST treat a place as present only when its folder can be read and its marker holds the expected placeId. |
| C5 | A-PLACE-1 MUST refuse a destination, and either folder of a purpose "same" task, that cannot be written to. |
| C6 | A-PLACE-1 MUST accept an original that cannot be written to for a backup or a checkpoint, and MUST then treat it as present only when it can be read and is not empty. |
| C7 | A-PLACE-1 MUST refuse a folder whose marker belongs to a known place that is still present at another path. |
| C8 | A-PLACE-1 MUST treat a marker that holds no valid placeId as missing, and MUST treat a place whose marker cannot be read for another reason as away. |
| V1 | With the marker removed from a folder, the place is reported as away and no run starts. |

---

### R-PLC-002 — Recognising a drive

**Requires:** R-PLC-001

**Requirement.** The marker says who the drive is, and the serial number confirms it. If they disagree, or if there is only half the evidence, BackSync asks.

| Marker | Partition serial | Hardware serial | Result |
|---|---|---|---|
| matches | matches | any | recognised |
| missing | matches | matches | recognised, marker renewed |
| missing | matches | differs or not reported | ask |
| missing | differs | matches | ask |
| matches | differs | any | ask |
| on two drives at once | any | any | use neither, ask |
| missing | differs | differs or not reported | unknown, left alone |
| of a drive that is not known | one of the two matches | | ask |
| of a drive that is not known | differs | differs or not reported | unknown, left alone |
| cannot be read now | any | any | away, no question |

A missing hardware serial number is no obstacle: the marker and the partition serial number are enough. Without the
marker, such a drive is asked about. Some USB cases report one number for every drive in them; that number alone
never makes a drive recognised.

**Rationale.** Writing to the wrong drive is the worst mistake this app can make; a question once in a year is cheap.

**A replacement** starts without history, so the next run makes a complete copy. An original on the replaced drive is
away until its folder is chosen again: an empty folder must never be taken for the original.

**Places stored with a letter** come from versions that did not know drives. They are looked for by their own marker,
because the letter may belong to another drive by now.

**Verification.** A table-driven test covers every row; a manual test uses two real drives.

**A copy of a whole drive.** A sector-by-sector copy of a known drive carries its marker and partition serial number.
Connected together with the original it is one of two drives with the same driveId (C5). Connected alone it is
recognised as the original (C2), also when its case reports another hardware serial number.

| | Statement |
|---|---|
| C1 | A-PLACE-1 MUST write `.backsync-drive/drive.json` with a new driveId to the root of a drive when it is set up, and record its partition name, partition serial number, hardware serial number, model, format and size. |
| C2 | A-PLACE-1 MUST recognise a drive when the marker's driveId and the partition serial number both match one known drive. |
| C3 | When the marker is missing, A-PLACE-1 MUST recognise a drive whose partition serial number and hardware serial number both match one known drive, provided that no other connected drive could be that drive, and write the marker again. |
| C4 | When the marker matches but the partition serial number does not, A-PLACE-1 MUST raise a question of kind unsureDrive. |
| C5 | When two connected drives carry the same driveId, A-PLACE-1 MUST use neither and raise a question. |
| C6 | When the marker is missing and at least one of the two serial numbers matches a known drive, but C3 does not apply, A-PLACE-1 MUST raise a question of kind unsureDrive. |
| C7 | A-PLACE-1 MUST NOT use the drive letter, the partition name or the size to recognise a drive. |
| C8 | No component MUST write to a drive while a question about it is open. |
| C9 | A-PLACE-1 MUST take over the new partition name and serial numbers when the user answers that it is the known drive. |
| C10 | When the marker holds a driveId that is not known, A-PLACE-1 MUST raise a question if one of the serial numbers matches a known drive, and otherwise treat the drive as unknown. |
| C11 | When the marker exists but cannot be read at the moment, A-PLACE-1 MUST treat the drive as away, without a question and without replacing the marker. |
| C12 | When the user has answered that a drive is something else, A-PLACE-1 MUST NOT use it or ask about it again until its marker or one of its serial numbers changes. |
| C13 | When the user answers that a drive replaces the known one, A-PLACE-1 MUST give it a new driveId, move the places of the known drive to it, make and mark the backup folders on it, and forget the known drive and the baselines, runs and last success of the links concerned. |
| C14 | A-PLACE-1 MUST refuse the answer of C13 when a folder it would mark carries the marker of another place. |
| C15 | A-PLACE-1 MUST refuse the answers "the known drive" and "a replacement" while the known drive itself is connected and recognised. |
| C16 | A-PLACE-1 MUST refuse to set up a drive that has no partition serial number, or that can be given no marker and reports no hardware serial number. |
| C17 | When a place is stored with a drive letter, the letter does not belong to a readable disk that is not external, and an external drive is connected, A-PLACE-1 MUST look for the place's marker on the external drives and store the place with the drive that carries it, provided that exactly one does and that drive is recognised or unknown; otherwise the place is away. |
| V1 | Exchanging the letters of two known drives changes no result. |

---

### R-PLC-003 — Noticing arrivals and departures

**Requires:** R-PLC-001, R-PLC-002

**Requirement.** Drives are noticed by Windows' own messages, with a regular look as a safety net. The NAS is probed gently, so that being away from home does not slow the computer.

For a drive letter mapped by other software there is no address to probe; there the access itself, with its time limit, is the test.

The regular look compares only which letters exist, which wakes no disk. Its price: a memory card put into a reader whose letter is always there is noticed by the notice only.

A drive whose case reports no hardware serial number cannot be told apart while it is locked. It is shown as away until it is unlocked.

C9 is about the regular look. The hourly look for the status (R-HLT-001) still reads the folders.

**Rationale.** File operations on an unreachable share can block for a long time, and messages can be missed during sleep.

**Verification.** Core tests with a fake Windows layer and clock; a manual test at home.

| | Statement |
|---|---|
| C1 | A-WIN-1 MUST report the arrival and removal of partitions from Windows' device notices, and MUST also compare the list of letters with a partition behind them every 30 seconds, at start and after sleep. |
| C2 | A-PLACE-1 MUST decide whether an arriving drive is known within 10 seconds of Windows offering its partition. |
| C3 | A-PLACE-1 MUST probe a network place every 30 seconds, and at once when the network changes, by a connection attempt to the port of file sharing (445) that ends after 2 seconds and sends nothing. |
| C4 | A-PLACE-1 MUST access a network path only after a successful probe, unless it is a mapped letter without an address, on a thread that is not the interface's, and MUST report the place as away when an access takes longer than 20 seconds. While such an access has not returned, it MUST NOT start another one to the same computer. |
| C5 | A-PLACE-1 MUST report a drive locked by BitLocker as locked, and MUST recognise it after it is unlocked without being asked. A locked drive is known by its hardware serial number only. |
| C6 | A-PLACE-1 MUST report a refused sign-in and a connection refused by Windows' security settings as two different states. Through a mapped letter without an address both are reported as away. |
| C7 | A-PLACE-1 MUST NOT change Windows security settings or store passwords. |
| C8 | A run that loses a place MUST stop, and MUST NOT record any file of that place as deleted. |
| C9 | While nothing has changed, the regular look of A-PLACE-1 MUST NOT read from an external drive that is neither locked nor unreadable, and MUST only probe a network place that is present and has an address, so that sleeping disks stay asleep. |
| C10 | After a notice of Windows, A-PLACE-1 MUST look at once and again 3 seconds later, because the partition may not be ready at the notice. |
| C11 | A-PLACE-1 MUST keep when a place was last seen, also when it goes away. |
| V1 | Unplugging the network cable during a run leaves the baseline free of deletions. |

---

### R-PLC-004 — Unplugging safely

**Requires:** R-PLC-003

**Requirement.** Asking for a drive back works from BackSync and from Windows.

**Rationale.** A folder watcher holds the drive open. Windows announces a removal so that programs can let go; an app that ignores this blocks the user. Watching the folder of an automatic task counts as work on its drive: it ends as soon as the drive is asked for, and begins again when the drive has arrived again or was not released.

**Verification.** Core tests for the order of steps, and a manual test with a real drive.

| | Statement |
|---|---|
| C1 | When the user asks to unplug a drive, A-RUN-1 MUST start no new file on it, let the current file finish or discard it after 10 seconds, and stop its runs. |
| C2 | A-WIN-1 MUST then close every handle on the drive and ask Windows to eject it. |
| C3 | A-UI-1 MUST say that the drive can be unplugged only after Windows has confirmed it, and MUST otherwise say that another program is using it. |
| C4 | A-WIN-1 MUST close its handles on a drive when Windows announces its removal through "Safely remove". |
| C5 | A-RUN-1 MUST NOT start work on an ejected drive until it has arrived again. |
| C6 | When Windows announces the removal of a drive, A-RUN-1 MUST give up the current file at once, and A-WIN-1 MUST answer Windows within 5 seconds. |
| C7 | Unplugging MUST cover every partition on the same device. |
| C8 | BackSync MUST use a drive again when its release was refused or failed, when the announced removal is cancelled, and when the drive is still there 30 seconds after the announcement. |
| C9 | While no work uses a drive and no folder of an automatic task is watched on it, BackSync MUST NOT keep a handle on it, and while Windows is asked to eject it, no look at the places may read from it. |
| C10 | When the work on the drive has not ended 10 seconds after the current file was given up, BackSync MUST NOT ask Windows, and MUST report the drive as still in use. |
| V1 | "Safely remove" in Windows is not refused because of BackSync. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.24 | 2026-12-27 | audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded |
| 0.4.22 | 2026-12-26 | as built (#21): when hints lead to a run, pauses after failures, and watched folders on a drive |
| 0.4.12 | 2026-12-26 | as built (#12): releasing a drive, from the window, the menu and Windows |
| 0.4.11 | 2026-12-26 | as built (#11): how arrivals and departures are noticed, the states of a place, and the window Drives and places |
| 0.4.10 | 2026-12-26 | as built (#10): how a drive is recognised, set up, replaced and asked about |
| 0.4.4 | 2026-12-26 | as built (#4): copied and damaged markers, places without a marker, who writes the marker, and the away state of Home |
| 0.4.0 | 2026-12-25 | NAS by network path; every order of attachment tested (#33) |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.22 | 2026-12-26 | as built (#21): when hints lead to a run, pauses after failures, and watched folders on a drive |
| 0.4.12 | 2026-12-26 | as built (#12): releasing a drive, from the window, the menu and Windows |
| 0.4.11 | 2026-12-26 | as built (#11): how arrivals and departures are noticed, the states of a place, and the window Drives and places |
| 0.4.10 | 2026-12-26 | as built (#10): how a drive is recognised, set up, replaced and asked about |
| 0.4.4 | 2026-12-26 | as built (#4): copied and damaged markers, places without a marker, who writes the marker, and the away state of Home |
| 0.4.0 | 2026-12-25 | NAS by network path; every order of attachment tested (#33) |
| 0.2.0 | 2026-12-25 | Page created |
