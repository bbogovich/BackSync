---
id: DLG-SETUP-05.CR-1
target: DLG-SETUP-05
kind: revision
version: 0.2.0
date: 2026-12-25
issue: "#32"
summary: "SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32)"
pins: [definition@0.2.0]
from: f30553d386ed
to: 028fd064dda1
---

## Clauses

@ S1 edit
~ state [-checkpoint without sharing:-]{+checkpoint:+} → "Each checkpoint[- on this drive-] needs the full 212 GB"

## Files

(none)
