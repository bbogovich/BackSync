---
id: SCR-HIST-01
title: History
status: active
version: 0.1.0
rev: 0
maturity: draft
area: HIST
order: 140
kind: screen
serves: [F-HLT-2]
satisfies: [F-HLT-2.AC1, F-HLT-2.AC2]
w: 1034
h: 636
hash: 99b731fe05b2
pins: [definition@0.2.0]
---

E1: Search | — | finds runs and files by name
E2: Filter | — | all, or only problems; one task or all
E3: Entries | the runs of the last 90 days | time, task and one sentence; opening an entry lists its files
E4: Check result | the last check of a drive | "41,870 files read, all fine", or the list of damaged files with "Copy them again"
S1: state empty: → "Nothing has happened yet"
S2: state no match: → "No file with that name in the last 90 days"
I1: entry: "History"
I2: "Save as a file…" writes the shown entries as a text file, for someone who helps
A1: entries are a list with the time first
