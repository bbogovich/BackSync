---
title: "Architecture elements"
spec_version: 0.4.34
status: draft
updated: 2026-12-27
page_id: ARCH.1
---

# Architecture elements

The sync engine is a class library that knows nothing about Windows or windows. It decides and copies; everything it needs from the operating system comes through interfaces that a thin Windows layer implements. That makes the risky part, deciding what to copy and delete, testable on any computer with made-up folders.

```mermaid
flowchart LR
  A_CHK_1["Checkpoints and restore<br/><small>A-CHK-1 · component</small>"]
  A_COPY_1["File mover<br/><small>A-COPY-1 · component</small>"]
  A_CORE_1["Sync engine<br/><small>A-CORE-1 · component</small>"]
  A_HLT_1["Status and history<br/><small>A-HLT-1 · component</small>"]
  A_PLACE_1["Place registry<br/><small>A-PLACE-1 · component</small>"]
  A_RUN_1["Scheduler<br/><small>A-RUN-1 · component</small>"]
  A_SCAN_1["Scanner and watcher<br/><small>A-SCAN-1 · component</small>"]
  A_STORE_1["Local store<br/><small>A-STORE-1 · component</small>"]
  A_UI_1["Tray app and window<br/><small>A-UI-1 · component</small>"]
  A_WIN_1["Windows layer<br/><small>A-WIN-1 · component</small>"]
  A_CHK_1 -->|"the present state"| A_SCAN_1
  A_CHK_1 -->|"all copying"| A_COPY_1
  A_COPY_1 -->|"free space and attributes"| A_WIN_1
  A_CORE_1 -->|"the state of each side"| A_SCAN_1
  A_CORE_1 -->|"every change to a file"| A_COPY_1
  A_CORE_1 -->|"baselines, questions and results"| A_STORE_1
  A_CORE_1 -->|"whether both places are present"| A_PLACE_1
  A_HLT_1 -->|"run results, and how far each check is"| A_STORE_1
  A_HLT_1 -->|"a turn for a check and for copying…"| A_RUN_1
  A_HLT_1 -->|"reading, comparing, setting aside and…"| A_COPY_1
  A_HLT_1 -->|"the list of a checkpoint"| A_CHK_1
  A_PLACE_1 -->|"connected partitions, device notices…"| A_WIN_1
  A_PLACE_1 -->|"known places and drives"| A_STORE_1
  A_PLACE_1 -->|"writing the marker, and trying whether…"| A_COPY_1
  A_RUN_1 -->|"runs"| A_CORE_1
  A_RUN_1 -->|"repeating checkpoints"| A_CHK_1
  A_RUN_1 -->|"arrivals and departures"| A_PLACE_1
  A_RUN_1 -->|"change hints"| A_SCAN_1
  A_SCAN_1 -->|"change notices and file attributes"| A_WIN_1
  A_UI_1 -->|"starting, pausing and stopping"| A_RUN_1
  A_UI_1 -->|"status and history"| A_HLT_1
  A_UI_1 -->|"checkpoints and restore"| A_CHK_1
  A_UI_1 -->|"drives and places"| A_PLACE_1
  A_UI_1 -->|"previews and questions"| A_CORE_1
```

#### A-CORE-1 — Sync engine

The heart of the app. Because planning only computes, thousands of cases can be tested in seconds.

**Level.** component · **Realizes.** F-MIR-1, F-MIR-2, F-BAK-1, F-SAF-2

| | Statement |
|---|---|
| P1 | provides: plan — the list of actions for one link, from two scans and the baseline |
| P2 | provides: run — a plan carried out, with progress, stop and a result |
| P3 | provides: preview — a plan that is never carried out |
| U1 | uses A-SCAN-1 — the state of each side |
| U2 | uses A-COPY-1 — every change to a file |
| U3 | uses A-STORE-1 — baselines, questions and results |
| U4 | uses A-PLACE-1 — whether both places are present |
| K1 | Planning MUST be a pure function of two scans, the baseline and the task's settings, with no access to files or the clock |
| K2 | It MUST NOT reference Windows or user-interface assemblies |

---

#### A-SCAN-1 — Scanner and watcher

Notices make it quick, scans make it right.

**Level.** component · **Realizes.** F-RUN-3, F-RUN-1

| | Statement |
|---|---|
| P1 | provides: scan — all files and folders of a place with size, time and attributes |
| P2 | provides: change hints — paths that probably changed |
| U1 | uses A-WIN-1 — change notices and file attributes |
| K1 | A change hint MUST only cause a path to be looked at again; it MUST NOT be taken as proof of a change |

---

#### A-COPY-1 — File mover

Everything dangerous goes through one door.

**Level.** component · **Realizes.** F-SAF-3, F-PLC-3

| | Statement |
|---|---|
| P1 | provides: copy, replace and remove — each checked, and each recoverable |
| P2 | provides: set-aside store — list, bring back and expire |
| U1 | uses A-WIN-1 — free space and attributes |
| K1 | It MUST be the only component that writes to, or removes from, the user's folders |

---

#### A-CHK-1 — Checkpoints and restore

A checkpoint is a folder anyone can open; this component only makes it convenient.

**Level.** component · **Realizes.** F-CHK-1, F-RST-1

| | Statement |
|---|---|
| P1 | provides: save, list, compare and delete checkpoints |
| P2 | provides: restore — from a checkpoint, a live backup or the set-aside store |
| U1 | uses A-SCAN-1 — the present state |
| U2 | uses A-COPY-1 — all copying |
| K1 | It MUST NOT change a finished checkpoint, except to delete it as a whole at the user's request |

---

#### A-PLACE-1 — Place registry

Drive letters end here.

**Level.** component · **Realizes.** F-PLC-1, F-PLC-2, F-PLC-3

| | Statement |
|---|---|
| P1 | provides: resolve — from a place to its present path, or "away" |
| P2 | provides: one event when the state of a place changes — present, away, locked, sign-in needed, blocked by Windows, unsure — and the last known state of each place without a new look |
| P4 | provides: the known drives and network places with their state, for SCR-PLACE-01 |
| P3 | provides: drives — set a drive up, the open questions about connected drives, and the answers to them |
| U1 | uses A-WIN-1 — connected partitions, device notices and network probes |
| U2 | uses A-STORE-1 — known places and drives |
| U3 | uses A-COPY-1 — writing the marker, and trying whether a folder can be written to |
| K1 | No other component MUST be given a path that this component has not resolved for the current run |

---

#### A-RUN-1 — Scheduler

Knows the order: folders kept the same first, then backups, then checkpoints.

**Level.** component · **Realizes.** F-RUN-1, F-RUN-2, F-RUN-3, F-BAK-2

| | Statement |
|---|---|
| P1 | provides: decide what runs next, and start, pause and stop it |
| U1 | uses A-CORE-1 — runs |
| U2 | uses A-CHK-1 — repeating checkpoints |
| U3 | uses A-PLACE-1 — arrivals and departures |
| U4 | uses A-SCAN-1 — change hints |
| K1 | It MUST take the time from an injected clock |

---

#### A-HLT-1 — Status and history

Status is worked out each time, so that it cannot stay green by accident.

**Level.** component · **Realizes.** F-HLT-1, F-HLT-2

| | Statement |
|---|---|
| P1 | provides: the status of each task and drive, and the overall status |
| P2 | provides: history entries, their search and the drive check |
| U1 | uses A-STORE-1 — run results, and how far each check is |
| U2 | uses A-RUN-1 — a turn for a check and for copying again, and when to give way |
| U3 | uses A-COPY-1 — reading, comparing, setting aside and copying a file |
| U4 | uses A-CHK-1 — the list of a checkpoint |
| K1 | A status MUST be computed from stored results and the clock, never set directly |

---

#### A-STORE-1 — Local store

One SQLite database in the user's local application data.

**Level.** component · **Realizes.** F-RUN-3, F-HLT-2

| | Statement |
|---|---|
| P1 | provides: settings, places, tasks, baselines, questions, run results and history |
| K1 | A change to a baseline MUST be durable before the action it records counts as done |

---

#### A-WIN-1 — Windows layer

All calls to Windows are in one place, behind interfaces.

**Level.** component · **Realizes.** F-PLC-2, F-PLC-3, F-RUN-1

| | Statement |
|---|---|
| P1 | provides: partitions with name, serial numbers, format, size and present path, for external drives only: those on USB, FireWire or a card reader, and those that Windows says can be unplugged while running |
| P2 | provides: device arrival and removal, whether a partition is locked by BitLocker, release and eject, power and sign-in state |
| P3 | provides: change notices, file attributes, free space and a network probe |
| P4 | provides: one running BackSync for each signed-in user, and a call to it when BackSync is started again |
| P5 | provides: the sign-in dialog of Windows for a network address; the password goes to Windows only |
| P6 | provides: what Windows starts for this user at the sign-in, and whether the user has switched it off in Windows, which is only read |
| P7 | provides: the entry in this user's list of installed apps, the link in the Start menu, whether a BackSync runs and the request that it ends, its start, and the deletion of its program files once it has ended |
| K1 | It MUST implement interfaces that A-CORE-1's library defines, so that tests can replace it |
| K2 | It MUST work without administrator rights |

---

#### A-UI-1 — Tray app and window

WPF, with view models that can be tested without a window.

**Level.** component · **Realizes.** F-SET-1, F-RUN-1, F-SAF-1

| | Statement |
|---|---|
| P1 | provides: the screens and dialogs of the design, the icon and the notifications |
| U1 | uses A-RUN-1 — starting, pausing and stopping |
| U2 | uses A-HLT-1 — status and history |
| U3 | uses A-CHK-1 — checkpoints and restore |
| U4 | uses A-PLACE-1 — drives and places |
| U5 | uses A-CORE-1 — previews and questions |
| K1 | It MUST NOT contain rules about what is copied or removed |
| K2 | File work MUST NOT run on the user-interface thread |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.34 | 2026-12-27 | as built (#31): BackSync installs, updates and removes itself for one user, and starts with Windows |
| 0.4.31 | 2026-12-27 | as built (#28): checking a drive, what counts as damaged, copying again, giving way, the reminder |
| 0.4.24 | 2026-12-27 | audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded |
| 0.4.11 | 2026-12-26 | as built (#11): how arrivals and departures are noticed, the states of a place, and the window Drives and places |
| 0.4.10 | 2026-12-26 | as built (#10): how a drive is recognised, set up, replaced and asked about |
| 0.4.4 | 2026-12-26 | as built (#4): copied and damaged markers, places without a marker, who writes the marker, and the away state of Home |
| 0.4.2 | 2026-12-26 | The Windows layer also provides the single running instance (#2) |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.31 | 2026-12-27 | as built (#28): checking a drive, what counts as damaged, copying again, giving way, the reminder |
| 0.4.24 | 2026-12-27 | audit (#35): brought in line with the code as built; missing two-way battery test case added; gaps of bug #43 recorded |
| 0.4.11 | 2026-12-26 | as built (#11): how arrivals and departures are noticed, the states of a place, and the window Drives and places |
| 0.4.10 | 2026-12-26 | as built (#10): how a drive is recognised, set up, replaced and asked about |
| 0.4.4 | 2026-12-26 | as built (#4): copied and damaged markers, places without a marker, who writes the marker, and the away state of Home |
| 0.4.2 | 2026-12-26 | The Windows layer also provides the single running instance (#2) |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
