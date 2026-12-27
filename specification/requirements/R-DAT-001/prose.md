**Requirement.** The memory stays on the laptop; a small copy of the settings travels with each drive.

**Rationale.** When the laptop is lost, the drive alone must be enough to go on. A new, empty laptop must not be mistaken for a folder whose files were deleted, so tasks arrive paused and know nothing of what their folders held.

The names of tasks, folders, drives and the computer can be read by whoever has the drive, as the files of the backup can; the settings say so. When the other computer stays in use, both write to the same folder on the drive. BackSync cannot see that from here, so the user is told to stop its tasks first. The checkpoints of the other computer can be brought back as before, but no task here counts or deletes them.

**Verification.** Core tests that end the process at random moments. Store tests that load the copy of one computer on another, with real folders.
