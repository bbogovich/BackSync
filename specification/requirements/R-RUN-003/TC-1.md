---
id: TC-1
title: The same plan
verifies: [C1, C2, C3, C4, C5, C6]
---

For 1,000 random cases, the preview's actions equal those of the run that follows, and the preview itself writes nothing.
Given a file added after the preview, then the run copies it too.
Given a first match or a large change, then the preview shows the question, and the run after it still asks.
Given new files of equal size on both sides, then the preview opens neither and shows them as to be compared.
Given a run that waits for a folder of the preview, then the run goes first and the preview begins again.
