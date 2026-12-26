---
id: SCR-PLACE-01.CR-1
target: SCR-PLACE-01
kind: correction
version: 0.3.9
date: 2026-12-26
issue: "#11"
summary: "as built (#11): how arrivals and departures are noticed, the states of a place, and the window Drives and places"
pins: [definition@0.4.0]
from: 44ee44056c4b
to: 50871c488afb
---

## Clauses

@ E1 edit
~ Drive card | one per known drive | friendly name, partition name, serial number, size and free [-room,-]{+room while it is connected,+} connected or away since when, and the tasks that use it
@ E2 edit
~ NAS card | one per network place | friendly name, connected or [-away,-]{+away since when, its network address,+} and the tasks that use it
@ S1 replace
- state away: → grey, "Away since 3 November"
+ state away: → grey, "Away since 3 November", with the year when it was another one, and "Away" alone when it was never seen
@ S2 edit
~ state locked: BitLocker →{+ "Away" and+} "Locked. Unlock it in Windows and BackSync carries [-on"-]{+on."+}
@ S3 edit
~ state sign-in needed: the NAS refuses the sign-in → "The NAS did not accept the user name or password", with a button {+"Sign in…" +}that opens the Windows sign-in
@ S4 edit
~ state NAS refused by Windows: unsigned connections → explains that this NAS uses an older kind of connection that Windows blocks, [-with-]{+because+} [-a-]{+others+} [-link-]{+could read or change what is sent, and says+} to {+look for an update of +}the [-help-]{+NAS+} [-page-]{+and to turn on the newer kind (SMB 3) in its settings+}
@ S5 insert after S4
+ state unsure: BackSync is not certain whether a connected drive is this one → says so, and that "Update now" asks
@ S6 insert after S5
+ state empty: no drive or NAS is used → "BackSync does not use an external drive or a NAS yet."
@ S7 insert after S6
+ state unreadable: what BackSync knows could not be read → says so, and to close the window and open it again
@ I3 insert after I1
+ the cards change by themselves when a drive or the NAS comes or goes
@ A2 insert after A1
+ each card is announced as one sentence: name and state

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -20,3 +20,4 @@
     HStack(spacing: 10) { Image(systemName: "windows.network"); Text("NAS").font(.headline); Spacer(); Status(kind: "ok", text: "Connected") }
-    Text("Used by: Documents, Family photos").foregroundStyle(.secondary)
+    Text("\\\\nas\\family").foregroundStyle(.secondary)
+    Text("Used by: Documents, Family photos")
   }
--- a/prose.md
+++ b/prose.md
@@ -1 +1,3 @@
 The partition name and serial number help a person match the card to the label on the drive.
+
+The picture shows the target. As built it is a window of its own, opened with the button "Drives and places" on Home, until the app has its navigation. E3, E4, E5 and I2 are not built, nor are the parts of E1 that say when the drive was last up to date and that it is late. The states S2 to S7 are described only by their clauses.
```
