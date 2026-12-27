**Requirement.** The file waits, everything else goes on, and the answer counts only for the versions the user saw.

"The state" of a version is its size and its time, and whether it is there; of a folder, the size of all in it and the
latest time. A question is also asked again when one side went back to what it was before.

**Rationale.** Rare, but the one case where the app could destroy work by being clever.

**Verification.** Core tests; view-model tests for the dialog.
