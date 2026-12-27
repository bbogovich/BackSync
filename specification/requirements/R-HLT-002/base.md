---
id: R-HLT-002
title: History
status: active
version: 0.2.0
rev: 0
page: REQ.HLT
slot: reqs
order: 120
source: [F-HLT-2.C1, F-HLT-2.AC1]
constrained_by: [A-HLT-1, M-RUN-1, M-RIT-1]
design: [SCR-HIST-01.E1, SCR-HIST-01.E2, SCR-HIST-01.E3, SCR-HIST-01.I2, SCR-HIST-01.S2]
requires: [R-SYN-003]
hash: ce79a3563241
pins: [specification@0.4.24]
---

C1: A-HLT-1 MUST record each run with its numbers, and each file copied, replaced, removed, skipped or asked about.
C2: A-HLT-1 MUST record arrivals, departures and answers.
C3: A-HLT-1 MUST keep entries for 90 days and then delete them.
C4: A-HLT-1 MUST find files by part of their name within 2 seconds among 500,000 entries.
C5: Entries MUST be shown as sentences in the words of the glossary; runs that found nothing to do MUST be left out of the list.
C6: "Save as a file" MUST write the entries shown as plain text, and nothing else.
V1: The full story of one file can be read from the search result.
<!-- file: TC-1.md -->
---
id: TC-1
title: One file's story
verifies: [C1, C2, C5]
---

Given a file that was copied, asked about, answered and removed, then a search lists the four events in order as sentences, and empty runs are not listed.
<!-- file: TC-2.md -->
---
id: TC-2
title: Age, speed and saving
verifies: [C3, C4, C6]
---

Given entries of 100 days, then those older than 90 are gone.
Given 500,000 entries, then a search answers within 2 seconds.
The saved text holds the filtered entries only.
<!-- file: prose.md -->
**Requirement.** The history answers "what happened to my file?".

**Rationale.** It is for the user first and for a helper second. The saved file contains file names, so it is made only when asked for.

**Verification.** Core tests, one of them for speed.
