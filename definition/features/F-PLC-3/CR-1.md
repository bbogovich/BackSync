---
id: F-PLC-3.CR-1
target: F-PLC-3
kind: clarification
version: 0.4.2
date: 2026-12-27
issue: "#35"
summary: "audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added"
from: 1633a18440db
to: 1f7eec1c9340
---

## Clauses

@ AC1 edit
~ Within 10 seconds of a known drive becoming available in Windows, its automatic tasks start and the [-user-]{+window shows it; when a drive that was away+} is [-told-]{+up to date again, BackSync says so beside the clock+} (UC-1).
@ AC4 edit
~ After the user asks to unplug, BackSync {+starts no new file on the drive, +}finishes the current [-file,-]{+one or gives it up after 10 seconds,+} lets go of the [-drive-]{+drive,+} and says it can be removed {+only when Windows has confirmed it +}(UC-2).

## Files

(none)
