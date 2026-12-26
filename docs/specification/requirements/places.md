---
title: "Requirements: Places and drives"
spec_version: 0.4.4
status: draft
updated: 2026-12-26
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
| missing | differs | differs | unknown, left alone |

**Rationale.** Writing to the wrong drive is the worst mistake this app can make; a question once in a year is cheap.

**Verification.** A table-driven test covers every row; a manual test uses two real drives.

| | Statement |
|---|---|
| C1 | A-PLACE-1 MUST write `.backsync-drive/drive.json` with a new driveId to the root of a drive when it is set up, and record its partition name, partition serial number, hardware serial number, model, format and size. |
| C2 | A-PLACE-1 MUST recognise a drive when the marker's driveId and the partition serial number both match one known drive. |
| C3 | When the marker is missing, A-PLACE-1 MUST recognise a drive whose partition serial number and hardware serial number both match one known drive, and write the marker again. |
| C4 | When the marker matches but the partition serial number does not, A-PLACE-1 MUST raise a question of kind unsureDrive. |
| C5 | When two connected drives carry the same driveId, A-PLACE-1 MUST use neither and raise a question. |
| C6 | When the marker is missing and only one of the two serial numbers matches, or the hardware serial number is not reported, A-PLACE-1 MUST raise a question. |
| C7 | A-PLACE-1 MUST NOT use the drive letter, the partition name or the size to recognise a drive. |
| C8 | No component MUST write to a drive while a question about it is open. |
| C9 | A-PLACE-1 MUST take over the new partition name and serial numbers when the user answers that it is the known drive. |
| V1 | Exchanging the letters of two known drives changes no result. |

---

### R-PLC-003 — Noticing arrivals and departures

**Requires:** R-PLC-001, R-PLC-002

**Requirement.** Drives are noticed by Windows' own messages, with a regular look as a safety net. The NAS is probed gently, so that being away from home does not slow the computer.

For a drive letter mapped by other software there is no address to probe; there the access itself, with its time limit, is the test.

**Rationale.** File operations on an unreachable share can block for a long time, and messages can be missed during sleep.

**Verification.** Core tests with a fake Windows layer and clock; a manual test at home.

| | Statement |
|---|---|
| C1 | A-WIN-1 MUST report the arrival and removal of partitions from Windows' device notices, and MUST also compare the list of partitions every 30 seconds, at start and after sleep. |
| C2 | A-PLACE-1 MUST decide whether an arriving drive is known within 10 seconds of Windows offering its partition. |
| C3 | A-PLACE-1 MUST probe a network place every 30 seconds, and at once when the network changes, by a connection attempt that ends after 2 seconds. |
| C4 | A-PLACE-1 MUST access a network path only after a successful probe, on a thread that is not the interface's, and MUST report the place as away when an access takes longer than 20 seconds. |
| C5 | A-PLACE-1 MUST report a drive locked by BitLocker as locked, and MUST recognise it after it is unlocked without being asked. |
| C6 | A-PLACE-1 MUST report a refused sign-in and a connection refused by Windows' security settings as two different states. |
| C7 | A-PLACE-1 MUST NOT change Windows security settings or store passwords. |
| C8 | A run that loses a place MUST stop, and MUST NOT record any file of that place as deleted. |
| V1 | Unplugging the network cable during a run leaves the baseline free of deletions. |

---

### R-PLC-004 — Unplugging safely

**Requires:** R-PLC-003

**Requirement.** Asking for a drive back works from BackSync and from Windows.

**Rationale.** A folder watcher holds the drive open. Windows announces a removal so that programs can let go; an app that ignores this blocks the user.

**Verification.** Core tests for the order of steps, and a manual test with a real drive.

| | Statement |
|---|---|
| C1 | When the user asks to unplug a drive, A-RUN-1 MUST start no new file on it, let the current file finish or discard it after 10 seconds, and stop its runs. |
| C2 | A-WIN-1 MUST then close every handle on the drive and ask Windows to eject it. |
| C3 | A-UI-1 MUST say that the drive can be unplugged only after Windows has confirmed it, and MUST otherwise say that another program is using it. |
| C4 | A-WIN-1 MUST close its handles on a drive when Windows announces its removal through "Safely remove". |
| C5 | A-RUN-1 MUST NOT start work on an ejected drive until it has arrived again. |
| V1 | "Safely remove" in Windows is not refused because of BackSync. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.4 | 2026-12-26 | as built (#4): copied and damaged markers, places without a marker, who writes the marker, and the away state of Home |
| 0.4.0 | 2026-12-25 | NAS by network path; every order of attachment tested (#33) |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.0 | 2026-12-25 | NAS by network path; every order of attachment tested (#33) |
| 0.2.0 | 2026-12-25 | Page created |
