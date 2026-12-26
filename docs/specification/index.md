---
title: "BackSync Specification"
spec_version: 0.2.0
status: draft
updated: 2026-12-25
page_id: HOME
---

# BackSync Specification

This specification says exactly what the software must do to deliver the [definition](../definition/index.md) with the [design](../design/index.md). Requirements are grouped by area; each lists its rules, the reason and its tests.

## The engine in one page

1. **Find.** Each place is recognised by its marker before anything else happens. A place that is not recognised is away, and nothing is concluded from it.
2. **Scan.** BackSync lists the files on each side with size and time.
3. **Compare with the baseline.** The baseline is the memory of what both sides held after the last sync.
4. **Plan.** Every file gets one action: copy, replace, remove, ask, skip or nothing.
5. **Guard.** If the plan would remove or replace unusually much, it waits for the user.
6. **Carry out.** Each file is copied under a temporary name, checked, and only then given its real name. What it replaces is set aside.
7. **Remember.** The baseline is updated file by file, so an interrupted run continues where it stopped.
8. **Report.** The run's result, including every skipped file, sets the status the user sees.

## Two-way decisions

| Side A since the last sync | Side B since the last sync | Action |
|---|---|---|
| unchanged | unchanged | nothing |
| changed or new | unchanged or absent as before | copy A to B |
| deleted | unchanged | remove from B |
| changed | changed, same contents | remember, copy nothing |
| changed | changed, different contents | ask |
| deleted | changed | ask |
| deleted | deleted | forget |

The table is the same with A and B exchanged. The rules are in [Two-way sync](requirements/sync.md).

## Reading it

[Architecture](architecture/elements.md) names the parts, the [data model](architecture/model.md) what is stored, and the [decisions](architecture/decisions.md) why it is built this way.

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.2.0 | 2026-12-25 | Page created |
