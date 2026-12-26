---
id: TC-3
title: Folders that cannot be written to
verifies: [C5, C6]
---

Given a read-only folder, when it is chosen as a destination or for "same", then it is refused with the reason "cannot write".
When it is chosen as the original of a backup, then it is accepted; when it later reads as empty, then it is away.
