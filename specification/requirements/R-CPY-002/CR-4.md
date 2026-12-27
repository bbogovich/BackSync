---
id: R-CPY-002.CR-4
target: R-CPY-002
kind: revision
version: 0.4.25
date: 2026-12-27
issue: "#43"
summary: "as built (#43): what an answer or 'Put them back' sets aside keeps its own days, 30 at least, and the texts say so"
from: 110380eead71
to: 80cda6b01895
---

## Clauses

@ C2 edit
~ A-COPY-1 MUST store with each set-aside file the time, the task, the [-reason and-]{+reason,+} the keepDays that [-applied,-]{+applied and whether they stay as they are (C3),+} as one line of JSON in `<date and time of the run>.jsonl` beside the folder, before it moves the file.
@ C3 edit
~ A-COPY-1 MUST delete set-aside files older than the task's keepDays once a day while the place is present; for a file that {+an answer to a file question (R-SAF-001.C4), "Put them back" (R-SAF-002.C7), +}a first match [-replaced -](C10) or[- that-] bringing a file back {+(C6) +}set [-aside (C6),-]{+aside,+} the keepDays stored with [-it-]{+it,+} [-count.-]{+at least 30, count instead.+}

## Files

```diff
--- a/TC-2.md
+++ b/TC-2.md
@@ -10,2 +10,6 @@
 Given a file that a first match replaced in a task that keeps files for less than 30 days or not at all, then it is there after 30 days and gone after 31.
+Given a task that keeps files for 7 days or not at all, then what an answer to a file question or "Put them back" set aside is there after 30 days and gone after 31; with keepDays 90 it is there after 90 and gone after 91.
+Given such a file set aside with keepDays 90, when the task keeps 7 days now, then it is still there after 90 days.
+Given a line of an earlier version, which does not say whether its keepDays stay, then the file is kept for the longer of the stored and the present keepDays.
+Given a line without keepDays or time, or with a value that is not known, then its file is there after 30 days.
 Given a full drive, then no set-aside file is deleted without the user's answer, and an offer names the oldest files that suffice, or none when they do not.
--- a/prose.md
+++ b/prose.md
@@ -2,3 +2,5 @@
 
-The records lie on the same drive as the files, so they are still there when BackSync is installed anew. A line without a file means nothing: it is written first, and a power cut may come between the two. Others can write to the drive too, therefore C8. When the user changes keepDays, the new number counts for files already set aside; switching it to 0 does not delete them early (C9).
+The records lie on the same drive as the files, so they are still there when BackSync is installed anew. A line without a file means nothing: it is written first, and a power cut may come between the two. Others can write to the drive too, therefore C8. When the user changes keepDays, the new number counts for files already set aside, except those that C3 names; switching it to 0 does not delete them early (C9).
+
+**What a line does not say.** A line that an earlier version wrote does not say whether its keepDays stay as they are. Such a file may come from an answer, so it is kept for the longer of the stored and the present keepDays; the lines of a first match and of bringing a file back are known by their reason. A line without keepDays counts as 30 days. A file whose line has no time, or cannot be read, is not deleted.
 
@@ -11,3 +13 @@
 **What keeps to the task's days.** The confirmed first run of a backup (R-BAK-001.C7) and a large change that the user goes ahead with (R-SAF-002.C6) are runs like any other: what they replace or remove is kept for keepDays, and not at all with 0. The text shown before each says so.
-
-**Not yet as required (bug #43).** In a task that keeps files for 7 days, what an answer to a file question or "Put them back" sets aside is deleted after 7 days, not 30. The first-match and file-question dialogs name the task's days, or say that nothing can be brought back, although 30 days are kept.
```
