---
id: TC-1
title: Marker written, reused and required
verifies: [C2, C4]
---

Given a folder without a marker, when it is chosen, then `.backsync/place.json` exists and holds the placeId.
When the same folder is chosen for a second task, then the placeId is the same.
When the marker is deleted or holds another id, then the place is away.
