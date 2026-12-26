**Requirement.** Drives are noticed by Windows' own messages, with a regular look as a safety net. The NAS is probed gently, so that being away from home does not slow the computer.

For a drive letter mapped by other software there is no address to probe; there the access itself, with its time limit, is the test.

The regular look compares only which letters exist, which wakes no disk. Its price: a memory card put into a reader whose letter is always there is noticed by the notice only.

A drive whose case reports no hardware serial number cannot be told apart while it is locked. It is shown as away until it is unlocked.

C9 is about the regular look. The hourly look for the status (R-HLT-001) still reads the folders.

**Rationale.** File operations on an unreachable share can block for a long time, and messages can be missed during sleep.

**Verification.** Core tests with a fake Windows layer and clock; a manual test at home.
