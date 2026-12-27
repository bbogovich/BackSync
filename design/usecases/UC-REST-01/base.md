---
id: UC-REST-01
title: Get files back from a checkpoint
status: active
version: 0.1.0
rev: 0
maturity: draft
area: REST
order: 170
persona: all
serves: [F-RST-1]
realizes: [F-RST-1.UC-1, F-RST-1.UC-2]
satisfies: [F-RST-1.AC1, F-RST-1.AC2, F-RST-1.AC3, F-RST-1.AC4]
screens: [SCR-REST-01]
flow: FL-REST-01
hash: 3fa6f357221e
pins: [definition@0.2.0]
---

G1: A deleted or spoiled file is back.
P1: The drive with the checkpoint is connected.
T1: The user opens "Get files back".
S1: On SCR-REST-01 the user picks the folder and the date.
S2: The list shows files deleted since then and files changed since then.
S3: The user ticks the files and can open the old version to look at it.
S4: The user clicks "Put back 2 files".
S5: BackSync puts them back and sets the present versions aside.
X1: S1 — the drive is away → its checkpoints are listed in grey with "Connect Home drive to use these"
X2: S4 — the original folder is not reachable, or this is a new computer → only "Put them in another folder" is offered
X3: S4 — the folder is also kept the same as another one → a line says that the files will appear there too
O1: The files are back, and the versions they replaced are under "Recently removed".
<!-- file: prose.md -->
The list starts with what is missing, because that is why people come here.
