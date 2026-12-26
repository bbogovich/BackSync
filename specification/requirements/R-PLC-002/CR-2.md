---
id: R-PLC-002.CR-2
target: R-PLC-002
kind: correction
version: 0.4.10
date: 2026-12-26
issue: "#10"
summary: "as built (#10): how a drive is recognised, set up, replaced and asked about"
from: e438fa581747
to: b327812a301e
---

## Clauses

@ C3 edit
~ When the marker is missing, A-PLACE-1 MUST recognise a drive whose partition serial number and hardware serial number both match one known drive, {+provided that no other connected drive could be that drive, +}and write the marker again.
@ C6 edit
~ When the marker is missing and [-only-]{+at least+} one of the two serial numbers [-matches,-]{+matches+} [-or-]{+a+} [-the-]{+known+} [-hardware-]{+drive,+} [-serial-]{+but+} [-number-]{+C3+} [-is-]{+does+} not [-reported,-]{+apply,+} A-PLACE-1 MUST raise a [-question.-]{+question of kind unsureDrive.+}
@ C10 insert after C9
+ When the marker holds a driveId that is not known, A-PLACE-1 MUST raise a question if one of the serial numbers matches a known drive, and otherwise treat the drive as unknown.
@ C11 insert after C10
+ When the marker exists but cannot be read at the moment, A-PLACE-1 MUST treat the drive as away, without a question and without replacing the marker.
@ C12 insert after C11
+ When the user has answered that a drive is something else, A-PLACE-1 MUST NOT use it or ask about it again until its marker or one of its serial numbers changes.
@ C13 insert after C12
+ When the user answers that a drive replaces the known one, A-PLACE-1 MUST give it a new driveId, move the places of the known drive to it, make and mark the backup folders on it, and forget the known drive and the baselines, runs and last success of the links concerned.
@ C14 insert after C13
+ A-PLACE-1 MUST refuse the answer of C13 when a folder it would mark carries the marker of another place.
@ C15 insert after C14
+ A-PLACE-1 MUST refuse the answers "the known drive" and "a replacement" while the known drive itself is connected and recognised.
@ C16 insert after C15
+ A-PLACE-1 MUST refuse to set up a drive that has no partition serial number, or that can be given no marker and reports no hardware serial number.
@ C17 insert after C16
+ When a place is stored with a drive letter, the letter does not belong to a readable disk that is not external, and an external drive is connected, A-PLACE-1 MUST look for the place's marker on the external drives and store the place with the drive that carries it, provided that exactly one does and that drive is recognised or unknown; otherwise the place is away.

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -3,3 +3,3 @@
 title: The table
-verifies: [C2, C3, C4, C6]
+verifies: [C2, C3, C4, C6, C10, C11]
 ---
--- a/TC-3.md
+++ b/TC-3.md
@@ -9 +9,2 @@
 When the answer is "the known drive", then the new serial number is stored and the drive is present.
+When the answer is "something else", then nothing is written to the drive and it is not asked about again.
--- /dev/null
+++ b/TC-4.md
@@ -0,0 +1,12 @@
+---
+id: TC-4
+title: Replacements, refusals and places with a letter
+verifies: [C12, C13, C14, C15, C16, C17]
+---
+
+Given a drive that was answered with "something else", when it is looked at again, then there is no question; when one of its serial numbers changes, then there is one.
+When the answer is "a replacement", then the backup is on the new drive under a new driveId, the next run makes a complete copy, and an original on the old drive is away.
+Given a folder on the new drive that carries another place's marker, when the answer is "a replacement", then it is refused and nothing changes.
+Given the known drive itself is connected, then "the known drive" and "a replacement" are refused.
+Given a write-protected drive without a hardware serial number, when it is set up, then it is refused; with one, it is accepted.
+Given a place stored with a letter, when its drive is connected under any letter, then the place is stored with that drive; when two drives carry the place's marker, then it is away.
--- a/prose.md
+++ b/prose.md
@@ -10,3 +10,10 @@
 | on two drives at once | any | any | use neither, ask |
-| missing | differs | differs | unknown, left alone |
+| missing | differs | differs or not reported | unknown, left alone |
+| of a drive that is not known | one of the two matches | | ask |
+| of a drive that is not known | differs | differs or not reported | unknown, left alone |
+| cannot be read now | any | any | away, no question |
+
+A missing hardware serial number is no obstacle: the marker and the partition serial number are enough. Without the
+marker, such a drive is asked about. Some USB cases report one number for every drive in them; that number alone
+never makes a drive recognised.
 
@@ -14,2 +21,8 @@
 
+**A replacement** starts without history, so the next run makes a complete copy. An original on the replaced drive is
+away until its folder is chosen again: an empty folder must never be taken for the original.
+
+**Places stored with a letter** come from versions that did not know drives. They are looked for by their own marker,
+because the letter may belong to another drive by now.
+
 **Verification.** A table-driven test covers every row; a manual test uses two real drives.
```
