---
id: M-PLC-1.CR-1
target: M-PLC-1
kind: correction
version: 0.4.4
date: 2026-12-26
issue: "#4"
summary: "as built (#4): copied and damaged markers, places without a marker, who writes the marker, and the away state of Home"
from: 3114976ec534
to: 9634054897ed
---

## Clauses

@ F6 insert after F5
+ hasMarker: bool — false for an original that cannot be written to

## Files

```diff
--- a/prose.md
+++ b/prose.md
@@ -1 +1 @@
-A folder with an identity. The marker is the file `.backsync/place.json` in the folder.
+A folder with an identity. The marker is the file `.backsync/place.json` in the folder. An original that cannot be written to has none, and is known by its path alone.
```
