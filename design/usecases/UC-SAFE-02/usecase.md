---
id: UC-SAFE-02
title: Be asked about a large change
status: active
version: 0.3.19
rev: 2
maturity: draft
area: SAFE
order: 200
persona: all
serves: [F-SAF-2]
realizes: [F-SAF-2.UC-1]
satisfies: [F-SAF-2.AC1, F-SAF-2.AC2]
screens: [SCR-HOME-02, SCR-HOME-01, DLG-SAFE-02]
flow: FL-SAFE-02
hash: f7330aa75eb4
pins: [definition@0.4.2]
refs: [DLG-SAFE-02, SCR-HOME-01]
---

G1: An accident does not reach the backup.
P1: Many files disappeared or changed at once.
T1: A notification says "“Family photos”: 340 files would be removed from the backup. Nothing was changed yet."
S1: DLG-SAFE-02 shows the numbers and examples.
S2: The user recognises the change as intended and clicks "Remove 340 files from the backup".
X1: S2 — it was a mistake → the user clicks "Put them back" and the files return from the backup to the original
X3: X1 — some files cannot be put back → SCR-HOME-01 names how many and one of them, and the task keeps waiting for them
X2: S2 — the user is not sure → "Leave everything as it is" keeps the task waiting
O1: The change was made on purpose, or was undone.
