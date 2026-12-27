---
id: UXR-GEN-001
title: Obvious words
status: active
version: 0.1.0
rev: 0
maturity: draft
area: GEN
order: 30
serves: [F-SET-1]
satisfies: [F-SET-1.AC1]
applies_to: [APP-1]
hash: 496c93e61976
pins: [definition@0.4.2, design@0.3.19]
---

C1: Every visible text MUST use the words of the glossary and MUST NOT use: sync direction, mirror, incremental, snapshot, baseline, UNC, volume, GUID, hash.
C2: A choice MUST be named by its purpose and MUST say in one sentence what happens to deleted files when that differs between the choices.
C3: A button MUST name what it does ("Remove 340 files from the backup"), never only "OK" or "Yes".
V1: A list of all texts contains none of the forbidden words, and no button is labelled "OK" or "Yes".
