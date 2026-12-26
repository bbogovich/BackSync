---
id: DLG-PLACE-01
title: What is this drive?
status: active
version: 0.1.0
rev: 0
maturity: draft
area: PLACE
order: 100
kind: dialog
over: [SCR-HOME-01]
serves: [F-PLC-2]
satisfies: [F-PLC-2.AC2, F-PLC-2.AC4]
w: 682
h: 636
hash: 0ddb13ed09af
pins: [definition@0.2.0]
---

E1: What Windows says | the drive | partition name, serial number, size, format and present letter
E2: Name | the partition name | the name used in BackSync
E3: This drive is kept somewhere else | — | sets a longer reminder time
E4: Question | why BackSync is unsure | "Home drive after a repair or a copy", "A new drive that replaces Home drive", "Something else, leave it alone"
S1: state new drive: → E2 and E3 are shown, E4 is hidden
S2: state unsure: the drive resembles a known one → E4 is shown and says what matches and what does not; nothing is copied until it is answered
S3: state two alike: two connected drives carry the same marker → asks for one to be unplugged
I1: entry: choosing an unknown drive during setup, "Add a drive" on SCR-PLACE-01, or an unsure match
I2: "Something else, leave it alone" is the default for S2
A1: the reason is read before the choices
