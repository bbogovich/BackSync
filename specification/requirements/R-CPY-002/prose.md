**Requirement.** The set-aside files lie in the hidden folder of the place itself. Moving there takes no time and no extra room, because it is the same drive. The real folder still equals the other side exactly.

The records lie on the same drive as the files, so they are still there when BackSync is installed anew. A line without a file means nothing: it is written first, and a power cut may come between the two. Others can write to the drive too, therefore C8. When the user changes keepDays, the new number counts for files already set aside, except those that C3 names; switching it to 0 does not delete them early (C9).

**What a line does not say.** A line that an earlier version wrote does not say whether its keepDays stay as they are. Such a file may come from an answer, so it is kept for the longer of the stored and the present keepDays; the lines of a first match and of bringing a file back are known by their reason. A line without keepDays counts as 30 days. A file whose line has no time, or cannot be read, is not deleted.

The offer of C5 names how many files and how much, and says that it cannot be undone. It is not made when even all of them would not suffice.

**Rationale.** A live copy repeats a mistake within a minute. This gives a month to notice.

**Verification.** Core tests with a fake clock.

**What keeps to the task's days.** The confirmed first run of a backup (R-BAK-001.C7) and a large change that the user goes ahead with (R-SAF-002.C6) are runs like any other: what they replace or remove is kept for keepDays, and not at all with 0. The text shown before each says so.
