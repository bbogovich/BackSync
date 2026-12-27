**Requirement.** A checkpoint is a dated folder with everything in it. Every checkpoint is a full copy.

**Rationale.** The user can open any checkpoint in File Explorer, even years later on another computer. Marking files read-only protects them from being edited by accident.

The drives are exFAT, which has no hard links, and the folders hold a couple of GB (SRC-2). Twelve monthly checkpoints of 2 GB are 24 GB.

An unfinished checkpoint is removed and not completed: files may have changed since, and a checkpoint shows one moment. When its task was removed from BackSync, it stays on the drive, because removing a task deletes nothing (R-RUN-002.C12).

**Verification.** Core tests on real temporary folders, because read-only marks need a real file system.
