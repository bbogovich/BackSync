**Requirement.** Each side is compared with what it held when both sides last agreed. The table on the [home page](../index.md) shows the result for each case.

A renamed file appears as one removal and one new file. It is copied again under its new name; recognising renames is left for later.

A folder that was deleted on one side stays on the other as long as something in it stays, also a file that BackSync leaves out, such as Thumbs.db.

**Rationale.** With a baseline, "new here" and "deleted there" are different things. Times are only compared with earlier times from the same side, so a wrong clock does no harm. Two seconds allow for file systems that store times coarsely.

**Verification.** A table-driven test for each combination, and a random test: many random changes on both sides, then a run, after which both sides agree apart from open questions.
