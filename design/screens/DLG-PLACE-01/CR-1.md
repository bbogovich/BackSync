---
id: DLG-PLACE-01.CR-1
target: DLG-PLACE-01
kind: correction
version: 0.3.8
date: 2026-12-26
issue: "#10"
summary: "as built (#10): how a drive is recognised, set up, replaced and asked about"
pins: [definition@0.4.0]
from: 0ddb13ed09af
to: 7c0e1f65b947
---

## Clauses

@ E4 edit
~ Question | why BackSync is unsure | "Home drive after a repair or a copy", "A new drive that replaces Home drive", "Something else, leave it [-alone"-]{+alone"; the first two cannot be chosen while the known drive itself is connected+}
@ E5 insert after E4
+ Problem | hidden | says that an answer could not be carried out, and what to check
@ S2 edit
~ state unsure: the drive resembles a known one → E4 is shown and says what matches and what does not; nothing is copied until it is [-answered-]{+answered; E2 and E3 are shown with the first two answers only+}
@ S3 edit
~ state two alike: two connected drives carry the same marker → asks for one to be [-unplugged-]{+unplugged; E2, E3 and E4 are hidden, and the button is "Check again"+}
@ I3 insert after I2
+ "Check again" → looks at the connected drives again; the dialog returns while the question is still open
@ I4 insert after I3
+ an answer that cannot be carried out → the dialog returns with E5
@ I5 insert after I4
+ "Cancel" → the question stays open; it is asked again after the next run or the next start

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -15,5 +15,5 @@
   VStack(alignment: .leading, spacing: 8) {
-    RadioButton("It is Home drive after a repair or a copy")
+    RadioButton("It is Home drive after a repair or a copy", checked: true)
     RadioButton("It is a new drive that replaces Home drive")
-    RadioButton("Something else, leave it alone", checked: true)
+    RadioButton("Something else, leave it alone")
   }
--- a/prose.md
+++ b/prose.md
@@ -1 +1,6 @@
 Asked once for each new drive, and again only when something does not add up.
+
+The reason in E4 differs by case: the mark agrees but the serial number does not; the serial number agrees but the mark
+is missing; it is the same device with another serial number; it carries the mark of a drive that BackSync does not
+know; or the known drive is connected too. The mockup shows the
+first case, after the first answer was chosen.
```
