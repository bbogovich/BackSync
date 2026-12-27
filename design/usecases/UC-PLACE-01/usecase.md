---
id: UC-PLACE-01
title: Connect a drive
status: active
version: 0.1.0
rev: 0
maturity: draft
area: PLACE
order: 130
persona: all
serves: [F-PLC-2, F-PLC-3, F-BAK-2]
realizes: [F-PLC-3.UC-1, F-PLC-2.UC-1, F-BAK-2.UC-1, F-BAK-2.UC-2]
satisfies: [F-PLC-2.AC1, F-PLC-3.AC1, F-BAK-2.AC1, F-BAK-2.AC2]
screens: [SCR-HOME-02, SCR-HOME-01, DLG-PLACE-01, SCR-PLACE-01]
flow: FL-PLACE-01
hash: dcf1be802ef0
pins: [definition@0.4.2, design@0.3.19]
---

G1: A drive that was away is brought up to date by plugging it in.
P1: The drive was set up before.
T1: The user plugs the drive in.
S1: BackSync recognises the drive and starts its automatic tasks.
S2: SCR-HOME-02 shows that work is going on.
S3: A notification says that the drive is up to date.
X1: S1 — the drive is locked with BitLocker → BackSync asks for it to be unlocked in Windows and starts by itself afterwards
X2: S1 — the drive resembles a known one but is not certain → DLG-PLACE-01 asks what it is
X3: S1 — the drive has never been seen → nothing happens; it can be added on SCR-PLACE-01
O1: The drive's date is today's.
