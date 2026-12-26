---
id: ADR-3
title: Remember the last agreed state
status: active
version: 0.2.0
rev: 0
page: ARCH.3
slot: decisions
order: 120
hash: 48c409ae76b5
---

D1: Two-way decisions compare each side with a stored baseline for that side
O1: rejected: newest file wins — clocks differ, and it cannot tell a new file from a deleted one
O2: rejected: keeping the baseline on the drive — it would be lost or outdated when a drive is used elsewhere, and a copy on each side can disagree
C1: Losing the local store means a new first match, which never deletes
