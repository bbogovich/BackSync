---
id: SCR-PLACE-01.CR-2
target: SCR-PLACE-01
kind: correction
version: 0.3.10
date: 2026-12-26
issue: "#12"
summary: "as built (#12): releasing a drive, from the window, the menu and Windows"
pins: [definition@0.4.1]
from: 50871c488afb
to: 43d17fbd5705
---

## Clauses

@ E3 replace
- Unplug | — | finishes the current file and releases the drive
+ Unplug | on the card of a connected drive; disabled while it is being released | finishes the current file and releases the drive; a notification says when it can be unplugged (SCR-HOME-02.E3)
@ S8 insert after S7
+ state being released: after "Unplug" → "BackSync finishes the current file and lets go of the drive. Wait until it says that the drive can be unplugged."
@ S9 insert after S8
+ state released: Windows has confirmed it → "Can be unplugged", until the drive is connected again
@ S10 insert after S9
+ state in use: Windows did not release the drive → "Another program is using this drive, so do not unplug it yet. Close what is open on it, then click Unplug again."

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -2,2 +2,2 @@
 
-The picture shows the target. As built it is a window of its own, opened with the button "Drives and places" on Home, until the app has its navigation. E3, E4, E5 and I2 are not built, nor are the parts of E1 that say when the drive was last up to date and that it is late. The states S2 to S7 are described only by their clauses.
+The picture shows the target. As built it is a window of its own, opened with the button "Drives and places" on Home, until the app has its navigation. The button of E3 is alone at the end of the card. E4, E5 and I2 are not built, nor are the parts of E1 that say when the drive was last up to date and that it is late. The states S2 to S10 are described only by their clauses.
```
