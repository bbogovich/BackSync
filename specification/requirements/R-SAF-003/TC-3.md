---
id: TC-3
title: One folder under several addresses
verifies: [C1, C2]
---

Given a folder on the NAS that a backup uses, when it, a folder in it or one above it is chosen through a letter whose address Windows does not name, then the marker shows it and it is refused.
Given an original and a destination that are one folder under two such addresses, then the check refuses them once the original has its marker.
Given a drive that has another letter than before, then a folder on it that a backup uses is refused.
