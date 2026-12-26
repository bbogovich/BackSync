---
id: SCR-HOME-01.CR-6
target: SCR-HOME-01
kind: correction
version: 0.3.9
date: 2026-12-26
issue: "#11"
summary: "as built (#11): how arrivals and departures are noticed, the states of a place, and the window Drives and places"
pins: [definition@0.4.0]
from: a2543b19b471
to: b4eb5333910f
---

## Clauses

@ S8 edit
~ state away: a folder is away, seen{+ as soon as it goes or comes back,+} at the start, every hour, after sleep [-or-]{+and+} when a run is started → the status is "Away" unless a more serious one applies, and a sentence names the folder, says that nothing is copied while it is away and asks to connect it or put it [-back-]{+back; for a locked drive, a refused sign-in and a NAS that Windows blocks the sentence says that instead and what to do+}
@ S14 insert after S13
+ state unsure: BackSync is not certain which drive is connected → the status is "Needs you", and a sentence says that "Update now" asks
@ I5 insert after I4
+ "Sign in…", only when the NAS refused the sign-in → opens the Windows sign-in, then starts the run
@ I6 insert after I5
+ "Drives and places" → opens SCR-PLACE-01

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -2,2 +2,2 @@
 
-The picture shows Home on an ordinary day. The states S5 to S13 and the buttons of I3 and I4 are described only by their clauses.
+The picture shows Home on an ordinary day. The states S5 to S14 and the buttons of I3 to I6 are described only by their clauses.
```
