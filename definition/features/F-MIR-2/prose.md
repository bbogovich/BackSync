**Problem.** The first sync is the dangerous one. There is no memory yet of what the folders used to agree on, so a file missing on one side may be new or may have been deleted, and nobody can tell.

**Change.** BackSync never guesses: it adds, it does not delete, and it asks about files that differ. A file deleted long ago on one side may come back; that is the price of not losing anything.
