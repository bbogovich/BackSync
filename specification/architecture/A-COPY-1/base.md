---
id: A-COPY-1
title: File mover
status: active
version: 0.2.0
rev: 0
page: ARCH.1
slot: elements
order: 30
level: component
realizes: [F-SAF-3, F-PLC-3]
hash: 88b3d232685d
---

P1: provides: copy, replace and remove — each checked, and each recoverable
P2: provides: set-aside store — list, bring back and expire
U1: uses A-WIN-1 — free space, attributes and hard links
K1: It MUST be the only component that writes to, or removes from, the user's folders
<!-- file: prose.md -->
Everything dangerous goes through one door.
