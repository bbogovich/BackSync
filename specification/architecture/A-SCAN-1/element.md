---
id: A-SCAN-1
title: Scanner and watcher
status: active
version: 0.2.0
rev: 0
page: ARCH.1
slot: elements
order: 20
level: component
realizes: [F-RUN-3, F-RUN-1]
hash: b2740eee1fab
---

P1: provides: scan — all files and folders of a place with size, time and attributes
P2: provides: change hints — paths that probably changed
U1: uses A-WIN-1 — change notices and file attributes
K1: A change hint MUST only cause a path to be looked at again; it MUST NOT be taken as proof of a change
