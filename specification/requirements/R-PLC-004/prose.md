**Requirement.** Asking for a drive back works from BackSync and from Windows.

**Rationale.** A folder watcher holds the drive open. Windows announces a removal so that programs can let go; an app that ignores this blocks the user.

**Verification.** Core tests for the order of steps, and a manual test with a real drive.
