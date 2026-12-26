**Problem.** Windows gives drive letters in the order drives are connected. A backup task that says "E:" may one day write to, or erase from, the wrong drive.

**Change.** BackSync knows each drive the way a person knows a book: by what it is, not by the shelf it stands on. The partition name and the serial number asked for in the request are both kept; a marker on the drive is added because some USB cases report no serial number of their own.
