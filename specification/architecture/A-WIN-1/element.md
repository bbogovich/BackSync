---
id: A-WIN-1
title: Windows layer
status: active
version: 0.3.0
rev: 1
page: ARCH.1
slot: elements
order: 90
level: component
realizes: [F-PLC-2, F-PLC-3, F-RUN-1]
hash: c6a35827a728
refs: [A-CORE-1]
---

P1: provides: partitions with name, serial numbers, format, size and present path
P2: provides: device arrival and removal, release and eject, power and sign-in state
P3: provides: change notices, file attributes, free space and a network probe
K1: It MUST implement interfaces that A-CORE-1's library defines, so that tests can replace it
K2: It MUST work without administrator rights
