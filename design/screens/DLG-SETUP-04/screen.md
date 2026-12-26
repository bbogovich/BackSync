---
id: DLG-SETUP-04
title: "Add a task: both folders contain files"
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SETUP
order: 50
kind: dialog
over: [SCR-HOME-01]
serves: [F-MIR-2]
satisfies: [F-MIR-2.AC1, F-MIR-2.AC2, F-MIR-2.AC3, F-MIR-2.AC4]
w: 754
h: 666
hash: 27e758b645e4
pins: [definition@0.2.0]
---

E1: Result | the comparison | four lines: already the same, only on the first, only on the second, different; each line opens its list of files
E2: What to do with files that differ | — | "Keep the newer one", "Keep the one on Laptop", "Keep the one on NAS", "Keep both", "Let me decide one by one"
E3: Promise | — | "Nothing is deleted. Versions that are not kept can be brought back for 30 days."
E4: Files that differ | the comparison | name and both dates; a double click opens a version
S1: state comparing: → "Comparing 18,240 files…" with progress and Stop
S2: state nothing differs: → E2 and E4 are hidden
S3: state one by one: → "Next" is on; the files become questions on Home and are left alone until answered
I1: entry: after DLG-SETUP-02, when both folders contain files
I2: "Keep the newer one" shows the hint "Uses the dates shown; check a few first"
A1: the lists are tables with column headings
