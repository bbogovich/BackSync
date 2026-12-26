**Requirement.** A checkpoint is a dated folder with everything in it. Files that did not change are stored once and appear in several checkpoints.

**Rationale.** The user can open any checkpoint in File Explorer, even years later on another computer. Marking files read-only protects shared ones from being edited by accident.

**Verification.** Core tests on real temporary folders, because links need a real file system.
