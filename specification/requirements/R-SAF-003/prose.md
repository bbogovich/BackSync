**Requirement.** Pairs that would copy into themselves or fight over a folder are refused with a reason.

**Rationale.** The same folder may be known as `N:\Docs` and as `\\nas\docs`; the marker shows that it is one.

A backup makes its destination like its original, so anything else that is written there would be removed again. That
is so whichever of the two tasks was there first (C2, C6). Two checkpoints may share a folder. The other task is named
in the reason.

A circle can also be closed by backups, or by a folder inside another one (C7). A chain is no circle: A–B and B–C are
accepted.

The folder that is suggested instead of a whole drive has the name of the task, or "BackSync" when Windows does not allow
that name (C5). The original may be a whole drive.

**Limit.** Folders are told to be one by their drive, their network address or their marker. Two folders without a
marker, reached under addresses that Windows does not connect, such as the name and the IP address of a NAS, look like
two. Once one of them has its marker, a second check notices it.

**Verification.** Core tests with tables of arrangements, on drives and a NAS that exist only in memory, and a test with
the real store that a refused destination stays as it was. Real drives, a real NAS and links were not tried.
