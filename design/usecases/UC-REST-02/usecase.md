---
id: UC-REST-02
title: Bring back a recently removed file
status: active
version: 0.3.24
rev: 3
maturity: draft
area: REST
order: 180
persona: all
serves: [F-SAF-3]
realizes: [F-SAF-3.UC-1]
satisfies: [F-SAF-3.AC1, F-SAF-3.AC3]
screens: [SCR-REST-01]
flow: FL-REST-02
hash: c20c837ac9f2
pins: [definition@0.4.3]
refs: [SCR-REST-01]
---

G1: A deletion that was already copied is undone.
P1: It happened within the number of days for which the task keeps removed files, 30 unless changed.
T1: The user opens "Get files back" and chooses "Recently removed".
S1: SCR-REST-01 lists files BackSync replaced or removed, newest first.
S2: The user searches by name and ticks the file.
S3: The user clicks "Put back 1 file".
X1: S1 — the file was kept on a drive that is away → it is not listed; the page says that only connected places are looked at
O1: The file is in its old folder and is copied to the other side as a new file.
