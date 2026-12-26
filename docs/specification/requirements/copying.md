---
title: "Requirements: Copying safely"
spec_version: 0.3.0
status: draft
updated: 2026-12-25
page_id: REQ.CPY
---

# Requirements: Copying safely

### R-CPY-001 — Copying a file safely

**Requirement.** Write beside, check, then rename. "Compare with what was written" means that the bytes are counted and fingerprinted on their way; reading the drive again is the job of the check in R-HLT-003.

**Rationale.** A rename within a folder either happens or does not. A half-written file under its real name would look like a change next time and spread.

**Verification.** Core tests with a destination that fails after any number of bytes.

| | Statement |
|---|---|
| C1 | A-COPY-1 MUST write a copy to a temporary name ending in `.backsync-part` in the destination folder, and give it the real name only when it is complete. |
| C2 | A-COPY-1 MUST flush the copy to the drive, and compare its size and the SHA-256 of the bytes read with what was written, before it gives the real name. |
| C3 | A-COPY-1 MUST give the copy the original's modified time, and record the time the destination then reports. |
| C4 | A-COPY-1 MUST skip a file that another program has open for writing, with the reason "in use", and MUST try again after 1, 5 and 15 minutes and at each later run. |
| C5 | A-COPY-1 MUST NOT keep the original from being opened or saved by other programs for longer than the reading takes. |
| C6 | A-COPY-1 MUST delete leftover `.backsync-part` files of its own at the start of a run. |
| C7 | A-COPY-1 MUST check the free room before a run and before each file, and keep 1 GB or 1% of the drive free, whichever is less. |
| V1 | At no moment does a file under its real name hold incomplete contents. |

---

### R-CPY-002 — Setting files aside

**Requires:** R-CPY-001

**Requirement.** The set-aside files lie in the hidden folder of the place itself. Moving there takes no time and no extra room, because it is the same drive. The real folder still equals the other side exactly.

**Rationale.** A live copy repeats a mistake within a minute. This gives a month to notice.

**Verification.** Core tests with a fake clock.

| | Statement |
|---|---|
| C1 | A-COPY-1 MUST move each file it is about to replace or remove to `.backsync/removed/<date and time of the run>/<path>` of the same place, before it does so. |
| C2 | A-COPY-1 MUST store with each set-aside file the time, the task and the reason. |
| C3 | A-COPY-1 MUST delete set-aside files older than the task's keepDays once a day while the place is present. |
| C4 | With keepDays 0, A-COPY-1 MUST remove and replace directly, and A-UI-1 MUST warn when this is chosen. |
| C5 | When a drive lacks room, A-COPY-1 MUST NOT delete set-aside files before their time, and MUST offer this to the user. |
| C6 | Bringing a file back MUST put it at its old path and set aside a present file of that name. |
| V1 | No code path removes a user's file without passing through this requirement or keepDays 0. |

---

### R-CPY-003 — Names, sizes and formats

**Requires:** R-CPY-001

**Requirement.** What a destination cannot store is said in words, at setup if possible.

**Rationale.** A Mac may write the same letter in two ways, and may allow characters that Windows does not.

**Verification.** Core tests with fake destinations of each format.

| | Statement |
|---|---|
| C1 | A-COPY-1 MUST skip a file whose name the destination does not allow, with a reason that says what to change. |
| C2 | A-COPY-1 MUST find out at setup whether a destination supports files of 4 GB or more, by the format for a drive and by asking Windows for a network place, and MUST accept NTFS and exFAT without a warning. |
| C3 | A-UI-1 MUST name the largest file when the destination cannot hold it, and MUST NOT let the task be created. |
| C4 | A-COPY-1 MUST compare names after bringing them to Unicode form C, and MUST keep the original's spelling when copying. |
| C5 | A file that later grows beyond the destination's limit MUST be skipped with its reason. |
| V1 | A name with an umlaut written by a Mac is not copied again at each run. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
| 0.2.0 | 2026-12-25 | Page created |
