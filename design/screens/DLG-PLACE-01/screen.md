---
id: DLG-PLACE-01
title: What is this drive?
status: active
version: 0.3.19
rev: 3
maturity: draft
area: PLACE
order: 100
kind: dialog
over: [SCR-HOME-01]
serves: [F-PLC-2]
satisfies: [F-PLC-2.AC2, F-PLC-2.AC4]
w: 682
h: 636
hash: 9f6a6822afe0
pins: [definition@0.4.2]
refs: [SCR-PLACE-01, SCR-TASK-01]
---

E1: What Windows says | the drive | partition name, serial number, size, format and present letter
E2: Name | the partition name | the name used in BackSync
E3: This drive is kept somewhere else | — | sets a longer reminder time
E4: Question | why BackSync is unsure | "Home drive after a repair or a copy", "A new drive that replaces Home drive", "Something else, leave it alone"; the first two cannot be chosen while the known drive itself is connected
E5: Problem | hidden | says that an answer could not be carried out, and what to check
S1: state new drive: → E2 and E3 are shown, E4 is hidden
S2: state unsure: the drive resembles a known one → E4 is shown and says what matches and what does not; nothing is copied until it is answered; E2 and E3 are shown with the first two answers only
S3: state two alike: two connected drives carry the same marker → asks for one to be unplugged; E2, E3 and E4 are hidden, and the button is "Check again"
I1: entry: choosing an unknown drive during setup or with "Add another drive" on SCR-TASK-01, "Add a drive" on SCR-PLACE-01, or an unsure match; while the window is closed or minimised a notification says that there is a question, and the dialog opens when it is clicked or when the window is opened
I2: "Something else, leave it alone" is the default for S2
I3: "Check again" → looks at the connected drives again; the dialog returns while the question is still open
I4: an answer that cannot be carried out → the dialog returns with E5
I5: "Cancel" → the question stays open; it is asked again after the next run or the next start
A1: the reason is read before the choices
