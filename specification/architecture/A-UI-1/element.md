---
id: A-UI-1
title: Tray app and window
status: active
version: 0.2.0
rev: 0
page: ARCH.1
slot: elements
order: 100
level: component
realizes: [F-SET-1, F-RUN-1, F-SAF-1]
hash: daa153277cc4
---

P1: provides: the screens and dialogs of the design, the icon and the notifications
U1: uses A-RUN-1 — starting, pausing and stopping
U2: uses A-HLT-1 — status and history
U3: uses A-CHK-1 — checkpoints and restore
U4: uses A-PLACE-1 — drives and places
U5: uses A-CORE-1 — previews and questions
K1: It MUST NOT contain rules about what is copied or removed
K2: File work MUST NOT run on the user-interface thread
