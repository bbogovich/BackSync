---
id: A-COPY-1
title: File mover
status: active
version: 0.3.0
rev: 1
page: ARCH.1
slot: elements
order: 30
level: component
realizes: [F-SAF-3, F-PLC-3]
hash: 401dce4fa592
refs: [A-WIN-1]
---

P1: provides: copy, replace and remove — each checked, and each recoverable
P2: provides: set-aside store — list, bring back and expire
U1: uses A-WIN-1 — free space and attributes
K1: It MUST be the only component that writes to, or removes from, the user's folders
