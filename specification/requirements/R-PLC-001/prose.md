**Requirement.** A place is a folder with an identity of its own. BackSync puts a small hidden marker into it and later believes that it has found the folder only when the marker is there.

**Rationale.** An empty mount point, a different NAS at a hotel or a newly formatted drive can all answer under the old address. Without a marker they would look like a folder whose files were deleted.

**Verification.** Core tests use made-up places; a manual test covers the real NAS.
