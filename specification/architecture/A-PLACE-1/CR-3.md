---
id: A-PLACE-1.CR-3
target: A-PLACE-1
kind: correction
version: 0.4.11
date: 2026-12-26
issue: "#11"
summary: "as built (#11): how arrivals and departures are noticed, the states of a place, and the window Drives and places"
from: 19df12b04b23
to: da0a14730018
---

## Clauses

@ P2 replace
- provides: events — arrived, left, unsure, locked, sign-in needed
+ provides: one event when the state of a place changes — present, away, locked, sign-in needed, blocked by Windows, unsure — and the last known state of each place without a new look
@ P4 insert after P2
+ provides: the known drives and network places with their state, for SCR-PLACE-01

## Files

(none)
