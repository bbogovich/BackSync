---
id: DLG-SETUP-04
title: "Add a task: both folders contain files"
status: active
version: 0.3.19
rev: 2
maturity: draft
area: SETUP
order: 50
kind: dialog
over: [SCR-HOME-01]
serves: [F-MIR-2]
satisfies: [F-MIR-2.AC1, F-MIR-2.AC2, F-MIR-2.AC3, F-MIR-2.AC4]
w: 754
h: 666
hash: 5808a9f15ecb
pins: [definition@0.4.2]
refs: [DLG-SETUP-02, DLG-SETUP-03, SCR-HOME-01]
---

E1: Result | the comparison | four lines: already the same, only on the first, only on the second, different; each line opens its list of files; a fifth line counts files that are left as they are because they cannot be read now
E2: What to do with files that differ | — | "Keep the newer one", "Keep the one on …" once for each folder, named with its place, "Keep both", "Let me decide one by one"; none is chosen to start with, and Next is off until one is
E3: Promise | the task's kept files | "Nothing is deleted. Versions that are not kept can be brought back for 30 days." during the setup, where DLG-SETUP-03 comes later; in a window of its own (I1) it names the task's number of days, or says that they cannot be brought back when the task keeps nothing
E4: Files that differ | the comparison | name and both dates; each date is a button that opens that version
S1: state comparing: → on DLG-SETUP-02, "Comparing 18,240 files…" with progress and Stop, which stays there
S2: state nothing differs: → E2 and E4 are hidden
S3: state one by one: → "Next" is on; the files become questions on Home and are left alone until answered
I1: entry: after DLG-SETUP-02, when both folders contain files; or "Choose…" on SCR-HOME-01.S11 for a task whose answer was not used, as after a restart: then in a window of its own with "Go ahead" and "Decide later"
I2: "Keep the newer one" shows the hint "Uses the dates shown; check a few first"
A1: the lists are tables with column headings
