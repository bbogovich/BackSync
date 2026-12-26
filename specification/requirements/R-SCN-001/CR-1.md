---
id: R-SCN-001.CR-1
target: R-SCN-001
kind: correction
version: 0.4.5
date: 2026-12-26
issue: "#5"
summary: "as built (#5): patterns match in any case and at every level, and reparse points that are no links are listed"
from: 0eeb54164637
to: 4e1785785d81
---

## Clauses

@ C8 insert after C7
+ A-SCAN-1 MUST compare names with the patterns of C3 without regard to upper and lower case, for files and folders at every level, and MUST leave out a matching folder with everything in it.
@ C9 insert after C8
+ A-SCAN-1 MUST list as ordinary a file or folder that Windows marks as a reparse point but that stands for no other one, as OneDrive's do, and MUST treat one as a link when Windows cannot tell.

## Files

```diff
--- /dev/null
+++ b/TC-4.md
@@ -0,0 +1,9 @@
+---
+id: TC-4
+title: Names in other cases, and reparse points that are no links
+verifies: [C8, C9]
+---
+
+Given "DOWNLOAD.TMP", "thumbs.DB" and a folder "download.tmp" with a file in it, at the top and in a subfolder, then none of them is in the listing, and none is reported as skipped.
+Given names that only resemble a pattern, such as "a.tmpl" and "my desktop.ini", then they are listed.
+Given folders and files that are reparse points but no links, then they are listed and copied like any other.
--- /dev/null
+++ b/TC-M1.md
@@ -0,0 +1,9 @@
+---
+id: TC-M1
+title: OneDrive, links and long paths on Windows
+verifies: [C4, C5, C6, C9]
+---
+
+Given a folder in OneDrive with one file that is always kept on this device and one that is online only, when it is backed up, then the first is copied, the second is named as not copied, and it is still online only afterwards.
+Given a symbolic link, a junction and a disk mounted in a folder, then all three are listed as skipped and nothing behind them is copied.
+Given a file whose path is longer than 260 characters, on the laptop and on a network share, while long paths are switched off in Windows, then it is copied.
--- a/prose.md
+++ b/prose.md
@@ -4,2 +4,4 @@
 
-**Verification.** Core tests on temporary folders and with a fake file system.
+A link and a file of OneDrive look alike in a listing: both are reparse points. Only the kind of the reparse point tells them apart, and Windows gives it without opening the file. Without that difference every file of a OneDrive folder would be skipped as a link.
+
+**Verification.** Core tests on temporary folders, with listings that are changed on the way to stand for OneDrive and for a folder that cannot be read. What Windows itself reports is checked by hand (TC-M1).
```
