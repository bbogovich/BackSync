---
id: UC-PLACE-03
title: Come home and catch up
status: active
version: 0.1.0
rev: 0
maturity: draft
area: PLACE
order: 150
persona: all
serves: [F-RUN-3, F-MIR-1]
realizes: [F-RUN-3.UC-1, F-MIR-1.UC-1]
satisfies: [F-RUN-3.AC1, F-RUN-3.AC2, F-RUN-3.AC3, F-RUN-3.AC4]
screens: [SCR-HOME-02, SCR-HOME-01, DLG-SAFE-01]
flow: FL-PLACE-02
hash: 6be28d9916a5
pins: [definition@0.4.2, design@0.3.19]
---

G1: After a trip, laptop, NAS and drives agree again.
P1: Files were changed while the NAS and the drive were away.
T1: The laptop joins the home network, or the drive is connected.
S1: BackSync finds the NAS and says "Catching up".
S2: Folders that are kept the same are compared and brought in step, in both directions.
S3: Backups that depend on them run next.
S4: SCR-HOME-01 shows each task as up to date.
X1: S2 — a file was changed both on the trip and at home → DLG-SAFE-01 asks; everything else goes on
X2: S3 — the drive is not connected → its backups wait
O1: Everything that can be reached agrees; what is still away is named.
