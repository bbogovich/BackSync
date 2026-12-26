**Context.** The user must be able to rely on the files even when the app is gone.

**Decision.** The method of `rsync --link-dest`. The link limit is from [CreateHardLink](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-createhardlinkw) (checked 2026-12-25).

**Consequences.** A damaged stored file is damaged in every checkpoint that shares it; checking a drive finds this.
