---
id: A-WIN-1
title: Windows layer
status: active
version: 0.4.10
rev: 3
page: ARCH.1
slot: elements
order: 90
level: component
realizes: [F-PLC-2, F-PLC-3, F-RUN-1]
hash: 5430968928bd
refs: [A-CORE-1]
---

P1: provides: partitions with name, serial numbers, format, size and present path, for external drives only: those on USB, FireWire or a card reader, and those that Windows says can be unplugged while running
P2: provides: device arrival and removal, release and eject, power and sign-in state
P3: provides: change notices, file attributes, free space and a network probe
P4: provides: one running BackSync for each signed-in user, and a call to it when BackSync is started again
K1: It MUST implement interfaces that A-CORE-1's library defines, so that tests can replace it
K2: It MUST work without administrator rights
