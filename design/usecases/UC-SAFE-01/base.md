---
id: UC-SAFE-01
title: Choose between two versions
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SAFE
order: 190
persona: all
serves: [F-SAF-1]
realizes: [F-SAF-1.UC-1]
satisfies: [F-SAF-1.AC1, F-SAF-1.AC2, F-SAF-1.AC3, F-SAF-1.AC4]
screens: [SCR-HOME-02, SCR-HOME-01, DLG-SAFE-01]
flow: FL-SAFE-01
hash: 28c236d1d13b
pins: [definition@0.2.0]
---

G1: The right version is on both sides.
P1: One file was changed on both sides since the last sync.
T1: A notification says "Budget.xlsx has two versions".
S1: The user clicks it, and DLG-SAFE-01 shows both versions with place, date and size.
S2: The user opens one or both to look.
S3: The user chooses one version, or "Keep both".
S4: BackSync puts the chosen version on both sides and sets the other aside.
X1: S3 — the user clicks "Decide later" → the file waits, and the question stays on Home
X2: S3 — the file was deleted on one side → the choices are "Keep the file" and "Delete it on both sides"
X3: S3 — a version changed again while the question was open → the new version is shown and the user chooses again
O1: Both sides hold the same version; the other can be brought back for 30 days.
<!-- file: prose.md -->
The dates are shown as information only. BackSync does not recommend the newer one, because clocks can be wrong.
