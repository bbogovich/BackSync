---
id: A-WIN-1.CR-3
target: A-WIN-1
kind: correction
version: 0.4.10
date: 2026-12-26
issue: "#10"
summary: "as built (#10): how a drive is recognised, set up, replaced and asked about"
from: bce979ad7c6c
to: 5430968928bd
---

## Clauses

@ P1 replace
- provides: partitions with name, serial numbers, format, size and present path
+ provides: partitions with name, serial numbers, format, size and present path, for external drives only: those on USB, FireWire or a card reader, and those that Windows says can be unplugged while running

## Files

(none)
