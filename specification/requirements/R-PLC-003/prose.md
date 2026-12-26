**Requirement.** Drives are noticed by Windows' own messages, with a regular look as a safety net. The NAS is probed gently, so that being away from home does not slow the computer.

For a drive letter mapped by other software there is no address to probe; there the access itself, with its time limit, is the test.

**Rationale.** File operations on an unreachable share can block for a long time, and messages can be missed during sleep.

**Verification.** Core tests with a fake Windows layer and clock; a manual test at home.
