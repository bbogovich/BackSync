**Requirement.** One direction only. The backup equals the original after each run; the original is only read.

Restoring with "Put them back" (R-SAF-002) is a separate action that the user starts. It is not part of a backup run.

**Rationale.** A backup in ordinary files is useful even without BackSync.

**Verification.** Core tests; the random test also watches every write to the original's side.
