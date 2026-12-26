**Problem.** The NAS was supposed to back itself up to a drive and silently stopped for almost four years.

**Change.** The laptop does the job instead: it reads the NAS and writes to a drive connected to the laptop, and it says when it last succeeded (F-HLT-1). The backup is a plain copy of the folder, so it stays useful even without BackSync.

A backup that always equals the original also repeats mistakes: delete a folder by accident and the backup deletes it too. F-SAF-2 and F-SAF-3 soften that, and checkpoints (F-CHK-1) solve it.
