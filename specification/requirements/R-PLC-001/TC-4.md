---
id: TC-4
title: Copied and damaged markers
verifies: [C7, C8]
---

Given a place that is present, when a copy of its folder, with the marker in it, is chosen, then it is refused with the reason "known elsewhere".
When the first folder is gone and the other one is chosen, then it is accepted as the same place at its new path.
Given a marker with text that is no placeId, when the folder is chosen, then it gets a new marker.
Given a marker that another program holds open, when the place is looked for, then it is away and its marker is not replaced.
