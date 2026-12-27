**Requirement.** The history answers "what happened to my file?".

**Rationale.** It is for the user first and for a helper second. The saved file contains file names, so it is made only when asked for.

**All names are kept.** There is no limit to the files of one entry. A run of 50,000 files adds about 4 MB, for 90 days.
A file that is left as it is run after run is stored once for all of them.

**Status is not history.** The status, the reminders and the dates of checkpoints follow from the last runs of a link. A task that has not run
for years must still say so, so C3 never deletes these.

**Limits.** After a power cut between the change of a file and the note of it, that one file can lack its note. A drive that leaves and comes back while
BackSync is not running is not noticed.

**Verification.** Core, store and presentation tests, one of them for speed.
