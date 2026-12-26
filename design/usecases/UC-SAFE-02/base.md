---
id: UC-SAFE-02
title: Be asked about a large change
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SAFE
order: 200
persona: all
serves: [F-SAF-2]
realizes: [F-SAF-2.UC-1]
satisfies: [F-SAF-2.AC1, F-SAF-2.AC2]
screens: [SCR-HOME-02, DLG-SAFE-02]
hash: 36b56d3a7b18
pins: [definition@0.2.0]
---

G1: An accident does not reach the backup.
P1: Many files disappeared or changed at once.
T1: A notification says "Family photos: 340 files would be removed from the backup".
S1: DLG-SAFE-02 shows the numbers and examples.
S2: The user recognises the change as intended and clicks "Remove 340 files from the backup".
X1: S2 — it was a mistake → the user clicks "Put them back" and the files return from the backup to the original
X2: S2 — the user is not sure → "Leave everything as it is" keeps the task waiting
O1: The change was made on purpose, or was undone.
<!-- file: prose.md -->
Nothing on the other side changes until the question is answered.
