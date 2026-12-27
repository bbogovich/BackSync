---
id: UC-PLACE-02
title: Unplug a drive safely
status: active
version: 0.3.19
rev: 1
maturity: draft
area: PLACE
order: 140
persona: all
serves: [F-PLC-3]
realizes: [F-PLC-3.UC-2]
satisfies: [F-PLC-3.AC4]
screens: [SCR-HOME-02, SCR-PLACE-01]
hash: 40101c0d6501
pins: [definition@0.4.2]
refs: [SCR-PLACE-01]
---

G1: The drive is taken away without harm.
P1: The drive is connected.
T1: The user chooses "Unplug Home drive" from the icon's menu or on SCR-PLACE-01.
S1: BackSync finishes the file it is copying and stops work on that drive.
S2: BackSync asks Windows to release the drive.
S3: A notification with the name of the drive says "The drive can be unplugged now."
X1: S2 — another program is using the drive → BackSync says that a program still has files open on it and offers to try again
X2: S1 — the user pulls the drive out without asking → the unfinished file is discarded and work resumes next time
O1: The drive is away; the remaining work is remembered.
