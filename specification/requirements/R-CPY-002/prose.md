**Requirement.** The set-aside files lie in the hidden folder of the place itself. Moving there takes no time and no extra room, because it is the same drive. The real folder still equals the other side exactly.

The records lie on the same drive as the files, so they are still there when BackSync is installed anew. A line without a file means nothing: it is written first, and a power cut may come between the two. Others can write to the drive too, therefore C8. When the user changes keepDays, the new number counts for files already set aside; switching it to 0 does not delete them early (C9).

The offer of C5 names how many files and how much, and says that it cannot be undone. It is not made when even all of them would not suffice.

**Rationale.** A live copy repeats a mistake within a minute. This gives a month to notice.

**Verification.** Core tests with a fake clock.

**What keeps to the task's days.** The confirmed first run of a backup (R-BAK-001.C7) and a large change that the user goes ahead with (R-SAF-002.C6) are runs like any other: what they replace or remove is kept for keepDays, and not at all with 0. The text shown before each says so.

**Not yet as required (bug #43).** In a task that keeps files for 7 days, what an answer to a file question or "Put them back" sets aside is deleted after 7 days, not 30. The first-match and file-question dialogs name the task's days, or say that nothing can be brought back, although 30 days are kept.
