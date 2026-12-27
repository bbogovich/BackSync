**Requirement.** Asking for a drive back works from BackSync and from Windows.

**Rationale.** A folder watcher holds the drive open. Windows announces a removal so that programs can let go; an app that ignores this blocks the user. Watching the folder of an automatic task counts as work on its drive: it ends as soon as the drive is asked for, and begins again when the drive has arrived again or was not released.

**Verification.** Core tests for the order of steps, and a manual test with a real drive.
