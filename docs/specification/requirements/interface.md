---
title: "Requirements: Interface"
spec_version: 0.4.21
status: draft
updated: 2026-12-26
page_id: REQ.UI
---

# Requirements: Interface

### R-UI-001 — Setting up a task

**Requires:** R-PLC-001, R-SAF-003, R-SYN-002, R-CPY-003

**Requirement.** Four short steps. The suggested answers are the right ones for most people.

**Rationale.** The purpose decides what happens to files, so it comes first and alone.

**Verification.** View-model tests for each purpose; the tutorials are the manual test.

| | Statement |
|---|---|
| C1 | A-UI-1 MUST lead through purpose, folders, time and summary, in this order, with Back at each step after the first and nothing written to the user's folders before "Start". |
| C2 | A-UI-1 MUST show the comparison of R-SYN-002 when both folders of a "same" task contain files, after the folders and before the time. |
| C3 | A-UI-1 MUST make the summary from the chosen settings, with the sentences on deleted files and on what BackSync will never do. |
| C4 | A-UI-1 MUST NOT enable Next while a folder is refused, does not fit or cannot hold the largest file. |
| C5 | "Help me choose" MUST lead by at most three questions to one of the three purposes; until checkpoints can be saved, the answers that ask for one say so and name the backup as the closest: "Do you change files in both places?", "Do you want to be able to go back to an earlier date?", "Should the copy follow every change?". |
| C6 | Cancel, and a start that is refused or fails, MUST leave no task and no marker behind. A name given to a drive is stored with "Start", and stays when that start fails later. |
| C7 | "Choose…" MUST accept a typed or pasted network path, and MUST offer the NAS by name once one of its folders has been used. |
| V1 | Each scenario of SRC-1 can be set up with the steps of its tutorial. |

---

### R-UI-002 — Words, messages and access

**Requirement.** The rules of the design, made testable.

**Rationale.** Plain language is lost one message at a time unless something checks it.

**Verification.** Tests over the catalogue and the view models; Narrator and contrast themes by hand.

| | Statement |
|---|---|
| C1 | All visible text MUST come from one catalogue, and none of it MUST contain a word that UXR-GEN-001 forbids. |
| C2 | Each problem message MUST have a text for what happened, for what it concerns and for what to do. |
| C3 | A-UI-1 MUST send only the notifications UXR-GEN-004 allows, and MUST combine questions of one run. |
| C4 | Clicking a notification MUST open the question or place it is about, also when the window was closed. |
| C5 | Every control MUST have an accessible name and be reachable by keyboard, and every status MUST have an icon and a word. |
| C6 | A-UI-1 MUST write unexpected errors to a log file and show a message with a next step instead of ending without a word. |
| C7 | Of an unexpected error the log MUST hold its kind, its numbers and where in the code it arose, and MUST NOT hold its text or the name of a file, a folder or a person. |
| V1 | A test reads the catalogue and fails on a forbidden word or an incomplete message. |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.21 | 2026-12-26 | as built (#20): setting up a task in four steps; as built (#20): the name of a drive is stored with Start |
| 0.4.16 | 2026-12-26 | as built (#16): texts name the place, a notification before a question, and what the log leaves out |
| 0.4.1 | 2026-12-25 | Choose a NAS folder by its network path (#33) |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.16 | 2026-12-26 | as built (#16): texts name the place, a notification before a question, and what the log leaves out |
| 0.4.1 | 2026-12-25 | Choose a NAS folder by its network path (#33) |
| 0.2.0 | 2026-12-25 | Page created |
