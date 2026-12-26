---
id: A-WIN-1.CR-4
target: A-WIN-1
kind: correction
version: 0.4.11
date: 2026-12-26
issue: "#11"
summary: "as built (#11): how arrivals and departures are noticed, the states of a place, and the window Drives and places"
from: 5430968928bd
to: a56ae6b4e482
---

## Clauses

@ P2 edit
~ provides: device arrival and removal,{+ whether a partition is locked by BitLocker,+} release and eject, power and sign-in state
@ P5 insert after P4
+ provides: the sign-in dialog of Windows for a network address; the password goes to Windows only

## Files

(none)
