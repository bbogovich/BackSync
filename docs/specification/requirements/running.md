---
title: "Requirements: Running"
spec_version: 0.2.0
status: draft
updated: 2026-12-25
page_id: REQ.RUN
---

# Requirements: Running

### R-RUN-001 — In the background

**Requirement.** The app is there from sign-in to sign-out and is not in the way.

**Rationale.** A user who closes a window does not mean to end the protection.

**Verification.** Core tests for the battery rule; the rest by hand on Windows, with a measurement.

| | Statement |
|---|---|
| C1 | A-UI-1 MUST start with Windows for the current user unless this is switched off, without opening its window. |
| C2 | Closing or minimising the window MUST leave the app running with its icon beside the clock. |
| C3 | A-UI-1 MUST end the app only by "Stop BackSync" or when Windows ends the session, and MUST let the current file finish or discard it. |
| C4 | Starting BackSync a second time MUST show the window of the running one. |
| C5 | With nothing to copy, BackSync MUST use less than 1% of the processor averaged over 10 minutes, full scans included, for 50,000 files on an internal disk. |
| C6 | BackSync MUST put off copies larger than 100 MB while the laptop runs on battery below 20%, unless this is switched off or the user started the run. |
| C7 | BackSync MUST put the icon back when Windows restarts its taskbar. |
| V1 | After signing in, the icon is there and no window has opened. |

---

### R-RUN-002 — What runs and when

**Requires:** R-SCN-002, R-SYN-003, R-BAK-001

**Requirement.** First agree, then back up, then freeze.

**Rationale.** If the backup ran first, it would hold files that change a minute later. Two runs on one drive would only slow each other.

**Verification.** Core tests with fake runs and a fake clock.

| | Statement |
|---|---|
| C1 | A-RUN-1 MUST start automatic links by itself, and links on request only when the user asks. |
| C2 | When several links are waiting, A-RUN-1 MUST run "same" links first, then backups, then checkpoints. |
| C3 | A-RUN-1 MUST NOT run two links at the same time that share a drive or a network place, and MAY run others together. |
| C4 | A-RUN-1 MUST start the first full scan within 10 seconds of a place's arrival. |
| C5 | A run started by the user MUST go before waiting automatic ones, without interrupting a run in progress. |
| C6 | "Pause" MUST hold automatic starts until it is ended, also over a restart, and MUST remind the user after 24 hours. |
| C7 | A-RUN-1 MUST report progress at least once a second, with files and bytes done and to do. |
| C8 | A-RUN-1 MUST keep the computer from going to sleep by itself during a run when it is on mains power. |
| V1 | After a trip the backup drive holds the versions that the "same" run produced. |

---

### R-RUN-003 — Show me first

**Requires:** R-SYN-001, R-BAK-001

**Requirement.** The preview is the real plan, only not carried out.

**Rationale.** A separate estimate would sooner or later differ from what happens.

**Verification.** Core test over random cases.

| | Statement |
|---|---|
| C1 | A-CORE-1 MUST make a preview with the same planner as a run, and MUST NOT write to any place or change the baseline. |
| C2 | A-UI-1 MUST show the number of files to be copied, replaced, removed, asked about and skipped, and the list. |
| C3 | A run started from a preview MUST scan and plan again. |
| V1 | A preview followed at once by a run gives the same actions. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.2.0 | 2026-12-25 | Page created |
