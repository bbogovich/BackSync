---
id: UC-HOME-02
title: Pause or stop BackSync
status: active
version: 0.3.19
rev: 0
maturity: draft
area: HOME
persona: all
serves: [F-RUN-1, F-RUN-2]
satisfies: [F-RUN-2.AC4, F-RUN-1.AC1]
screens: [SCR-HOME-01, SCR-HOME-02, SCR-TASK-01, DLG-HOME-01]
flow: FL-HOME-02
hash: 471880a85f87
pins: [definition@0.4.2]
---

G1: BackSync holds back, for one task or for everything, without forgetting what it has to do.
P1: At least one task exists.
T1: The user wants nothing to be copied for a while.
S1: The user clicks "Pause everything" on SCR-HOME-01 or in the menu of SCR-HOME-02.
S2: SCR-HOME-01 says that changes are not being copied, and the icon shows that everything is paused.
S3: The user clicks "Continue", and what waited runs by itself again.
X1: S1 — only one task is to wait → on SCR-TASK-01 the user clicks "Pause this task", and later "Continue"
X2: S2 — a day has passed → one notification reminds the user that everything is still paused
X3: S1 — BackSync is to end altogether → the user chooses "Stop BackSync" in the menu and confirms on DLG-HOME-01
O1: A pause stays also after a restart, and a run that the user starts still happens.
