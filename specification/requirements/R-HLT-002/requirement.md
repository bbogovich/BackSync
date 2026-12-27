---
id: R-HLT-002
title: History
status: active
version: 0.4.30
rev: 1
page: REQ.HLT
slot: reqs
order: 120
source: [F-HLT-2.C1, F-HLT-2.AC1]
constrained_by: [A-HLT-1, M-HIS-1, M-RIT-1, M-RUN-1]
design: [SCR-HIST-01.E1, SCR-HIST-01.E2, SCR-HIST-01.E3, SCR-HIST-01.E5, SCR-HIST-01.I2, SCR-HIST-01.S2]
requires: [R-SYN-003]
hash: 7ced18ad58fd
pins: [specification@0.4.24]
refs: [A-HLT-1]
---

C1: A-HLT-1 MUST record each run with its numbers, and each file copied, replaced, removed, skipped or asked about; of a checkpoint only the files that were left out, because it has its own list of the others.
C2: A-HLT-1 MUST record arrivals and departures of drives and of computers on the network, answers, large changes that were put back, and files that the user got back, also when that was undone.
C3: A-HLT-1 MUST keep entries for 90 days and then delete them, with the results of runs of that age; the last run and the last finished run of each link, and its last success, MUST stay whatever their age.
C4: A-HLT-1 MUST find files by part of their name within 2 seconds among 500,000 entries.
C5: Entries MUST be shown as sentences in the words of the glossary; runs that found nothing to do MUST be left out of the list, also when they only left the same files as they are, for the same reasons, as the run listed before them.
C6: "Save as a file" MUST write the entries shown as plain text, and nothing else.
C7: The files that an entry names MUST be those that were changed, also when a run was stopped or cut off; a run that was cut off is listed as stopped.
C8: A failure to write the history MUST NOT end a run.
V1: The full story of one file can be read from the search result.
