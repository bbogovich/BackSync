---
id: SCR-PLACE-01.CR-3
target: SCR-PLACE-01
kind: revision
version: 0.3.14
date: 2026-12-26
issue: "#16"
summary: "as built (#16): texts name the place, a notification before a question, and what the log leaves out"
pins: [definition@0.4.1]
from: 43d17fbd5705
to: 15d757f71306
---

## Clauses

@ S2 edit
~ state locked: BitLocker → "Away" and [-"Locked.-]{+"“Home drive” is locked.+} Unlock it in Windows and BackSync carries on."
@ S3 edit
~ state sign-in needed: the NAS refuses the sign-in → "The NAS {+“Nas” +}did not accept the user name or [-password",-]{+password. Sign in, or ask whoever looks after the NAS.",+} with a button "Sign in…" that opens the Windows sign-in
@ S5 edit
~ state unsure: BackSync is not certain whether a connected drive is this one → {+names it and +}says so, and that "Update now" asks
@ S10 edit
~ state in use: Windows did not release the drive → "Another program is using [-this-]{+“Home+} [-drive,-]{+drive”,+} so do not unplug it yet. Close what is open on it, then click Unplug again."
@ S11 insert after S10
+ state still at work: BackSync itself did not finish in time → "BackSync has not let go of “Home drive” yet, so do not unplug it. Wait a moment, then click Unplug again."

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -2,2 +2,2 @@
 
-The picture shows the target. As built it is a window of its own, opened with the button "Drives and places" on Home, until the app has its navigation. The button of E3 is alone at the end of the card. E4, E5 and I2 are not built, nor are the parts of E1 that say when the drive was last up to date and that it is late. The states S2 to S10 are described only by their clauses.
+The picture shows the target. As built it is a window of its own, opened with the button "Drives and places" on Home, until the app has its navigation. The button of E3 is alone at the end of the card. E4, E5 and I2 are not built, nor are the parts of E1 that say when the drive was last up to date and that it is late. The states S2 to S11 are described only by their clauses.
```
