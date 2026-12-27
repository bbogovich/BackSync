---
id: SCR-HOME-02.CR-5
target: SCR-HOME-02
kind: correction
version: 0.3.19
date: 2026-12-27
issue: "#35"
summary: "design audit: corrected to the app as built (#35)"
pins: [definition@0.4.2]
from: 66389a4395e7
to: 820c1147b6f4
---

## Clauses

@ E3 edit
~ Notification | see UXR-GEN-004 | title, one sentence, and a click opens {+what it is about: a file with two versions or one changed and deleted opens DLG-SAFE-01 at that file; a first run that waits, and several questions of one run told as one, open +}the [-question;-]{+window at the first of them; a question about a drive opens DLG-PLACE-01;+} "Your backup is late" names the original, the backup, the days and the next step, and {+"Your backup has +}a [-click-]{+problem"+} [-opens-]{+names the folder, and both open+} SCR-HOME-01;{+ a drive or folder that was away has its name as the title, with "It was away, and is up to date again.";+} "The drive can be unplugged now." has the name of the drive as its title, and a click opens SCR-PLACE-01; a large change names the original and how many files would be removed or replaced, with "Nothing was changed yet.", once for each change, and a click opens DLG-SAFE-02; "BackSync is still paused" comes once, a day after "Pause everything", and a click opens SCR-HOME-01
@ S1 edit
~ state all away: every other place is away → the icon shows the [-moon-]{+moon,+} and [-"Waiting-]{+the+} [-for-]{+tooltip and+} the [-NAS-]{+menu+} [-and-]{+say+} [-Home-]{+"Away",+} [-drive"-]{+with when the task was last up to date+}
@ I1 edit
~ a{+ left+} click opens [-SCR-HOME-01;-]{+the window (SCR-HOME-01, or the page that was left open);+} a right click opens the menu

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -8,3 +8,3 @@
     Text("Budget.xlsx has two versions").bold()
-    Text("It was changed on the laptop and on the NAS. Choose which one to keep.")
+    Text("“Budget.xlsx” was changed in both places. Choose which one to keep.")
   }
@@ -12,3 +12,3 @@
   VStack(alignment: .leading, spacing: 2) {
-    Status(kind: "ask", text: "1 file needs you").padding(8)
+    Status(kind: "ask", text: "Needs you · last up to date 27/12/2026 18:20").padding(8)
     Divider()
```
