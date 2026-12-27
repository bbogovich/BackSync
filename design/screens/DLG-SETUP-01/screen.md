---
id: DLG-SETUP-01
title: "Add a task: what do you want to do?"
status: active
version: 0.3.19
rev: 2
maturity: draft
area: SETUP
order: 20
kind: dialog
over: [SCR-HOME-01]
serves: [F-SET-1]
satisfies: [F-SET-1.AC1]
w: 754
h: 568
hash: 8ca6750c60a9
pins: [definition@0.4.2]
refs: [DLG-SETUP-02, SCR-HOME-01]
---

E1: Keep two folders the same | — | "Work in either folder. Changes and deletions are repeated in the other."
E2: Keep a backup up to date | — | "A copy that always looks like the original. Files you delete are deleted from the copy too, and can be brought back for 30 days."
E3: Save a checkpoint | hidden until checkpoints can be saved | "A copy of today's files that never changes. Use it to get old versions back later."
E4: Help me choose | — | asks up to three short questions, each with two buttons for the answer, and ends by choosing one of the choices; an answer that asks for a checkpoint explains, until these can be saved, that a backup comes closest
S1: state initial: nothing chosen → Next is off
I1: entry: "Add a task" on SCR-HOME-01
I2: Next opens DLG-SETUP-02, in the same window like every step
I3: a purpose clicked on SCR-HOME-01.S1 → the setup begins at DLG-SETUP-02 with it chosen; "Back" leads here
A1: the choices are one group; arrow keys move between them, and the explanation is read with the name
