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
