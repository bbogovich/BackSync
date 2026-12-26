---
id: SCR-HOME-01.CR-7
target: SCR-HOME-01
kind: correction
version: 0.3.10
date: 2026-12-26
issue: "#12"
summary: "as built (#12): releasing a drive, from the window, the menu and Windows"
pins: [definition@0.4.1]
from: b4eb5333910f
to: e49f053c7332
---

## Clauses

@ S8 edit
~ state away: a folder is away, seen as soon as it goes or comes back, at the start, every hour, after sleep and when a run is started → the status is "Away" unless a more serious one applies, and a sentence names the folder, says that nothing is copied while it is away and asks to connect it or put it back; for a locked drive, a refused [-sign-in and-]{+sign-in,+} a NAS that Windows blocks{+ and a drive that BackSync has let go of to be unplugged+} the sentence says that instead and what to do

## Files

(none)
