---
id: F-PLC-2.CR-1
target: F-PLC-2
kind: correction
version: 0.4.2
date: 2026-12-27
issue: "#35"
summary: "audit (#35): a sector-by-sector copy is told from its original only when both are connected, as built"
from: 74773d959e2c
to: 4e7c1df47c17
---

## Clauses

@ AC4 edit
~ A drive that was [-copied sector-]{+erased+} by [-sector, erased-]{+formatting,+} or [-replaced-]{+replaced,+} is not used [-silently;-]{+silently:+} the user is asked what it is {+when it still resembles a known drive, and it is otherwise left unused +}(UC-2).
@ AC5 insert after AC4
+ A sector-by-sector copy connected together with its original is not used until the user has answered (UC-2).
@ N1 insert after AC5
+ A sector-by-sector copy of a known drive, connected without the original, carries its marker and partition serial number and is taken for it.

## Files

(none)
