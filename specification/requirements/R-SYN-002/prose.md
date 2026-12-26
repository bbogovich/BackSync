**Requirement.** The first time, BackSync adds and asks but does not remove.

**Rationale.** The user's copies have drifted for years. A file missing on one side may have been deleted on purpose, but nothing records that. A file too many is a nuisance; a file too few may be a loss.

Reading everything over the network could take days on an old NAS, so files that agree in name, size and time are taken as the same.

The answer is about the versions the user saw. What changed after the comparison was not part of it, so it becomes a question.

What the choice replaces is kept for at least 30 days, whatever the task keeps otherwise (R-CPY-002), because the dialog promises it (DLG-SETUP-04.E3).

**Verification.** Core tests with small trees for each choice, with random trees, and with a run that is cut off before each change.
