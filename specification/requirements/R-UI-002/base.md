---
id: R-UI-002
title: Words, messages and access
status: active
version: 0.2.0
rev: 0
page: REQ.UI
slot: reqs
order: 150
source: [F-SET-1.AC1, F-RUN-1.C3, F-RUN-1.AC3, F-HLT-1.AC2]
constrained_by: [A-UI-1]
design: [UXR-GEN-001, UXR-GEN-002, UXR-GEN-003, UXR-GEN-004]
hash: d1ca8729b959
---

C1: All visible text MUST come from one catalogue, and none of it MUST contain a word that UXR-GEN-001 forbids.
C2: Each problem message MUST have a text for what happened, for what it concerns and for what to do.
C3: A-UI-1 MUST send only the notifications UXR-GEN-004 allows, and MUST combine questions of one run.
C4: Clicking a notification MUST open the question or place it is about, also when the window was closed.
C5: Every control MUST have an accessible name and be reachable by keyboard, and every status MUST have an icon and a word.
C6: A-UI-1 MUST write unexpected errors to a log file and show a message with a next step instead of ending without a word.
V1: A test reads the catalogue and fails on a forbidden word or an incomplete message.
<!-- file: TC-1.md -->
---
id: TC-1
title: The catalogue
verifies: [C1, C2]
---

No text contains a forbidden word, and every problem has its three parts.
<!-- file: TC-2.md -->
---
id: TC-2
title: Notifications
verifies: [C3, C4]
---

Given 12 questions in one run, then there is one notification, and its click opens the first question.
Given an event that is not on the list, then there is none.
<!-- file: TC-M1.md -->
---
id: TC-M1
title: Access
verifies: [C5, C6]
---

On Windows, use every screen with the keyboard and Narrator and in a contrast theme. Cause an unexpected error in a test build; a message appears and the log has the details.
<!-- file: prose.md -->
**Requirement.** The rules of the design, made testable.

**Rationale.** Plain language is lost one message at a time unless something checks it.

**Verification.** Tests over the catalogue and the view models; Narrator and contrast themes by hand.
