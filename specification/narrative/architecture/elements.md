---
title: "Architecture elements"
spec_version: 0.2.0
status: draft
updated: 2026-12-25
page_id: ARCH.1
---

# Architecture elements

The sync engine is a class library that knows nothing about Windows or windows. It decides and copies; everything it needs from the operating system comes through interfaces that a thin Windows layer implements. That makes the risky part, deciding what to copy and delete, testable on any computer with made-up folders.

<!-- diagram: components -->

<!-- slot: elements -->

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.2.0 | 2026-12-25 | Page created |
