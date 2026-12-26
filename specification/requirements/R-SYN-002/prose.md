**Requirement.** The first time, BackSync adds and asks but does not remove.

**Rationale.** The user's copies have drifted for years. A file missing on one side may have been deleted on purpose, but nothing records that. A file too many is a nuisance; a file too few may be a loss.

Reading everything over the network could take days on an old NAS, so files that agree in name, size and time are taken as the same.

**Verification.** Core tests with small trees for each choice.
