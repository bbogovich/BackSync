namespace BackSync.Core;

/// <content>Putting back file after file, while nothing else works on the folders.</content>
public sealed partial class FileRestorer
{
    private const int LongestName = 255;
    private const int LongestPath = 32_000;

    /// <summary>Why this one file is left as it is.</summary>
    private sealed class LeftException(RestoreReason reason) : Exception
    {
        public RestoreReason Reason => reason;
    }

    /// <param name="from">The folder that is copied from; null when files are only moved within the place.</param>
    /// <param name="hasList">Whether it is a checkpoint, so that a file without a fingerprint is not to be trusted.</param>
    private sealed class Session(
        FileRestorer owner, string? from, bool hasList, string to, RestoreTarget target, SetAsideRule rule, HistoryRun notes,
        CancellationToken noNewFile, CancellationToken cancellationToken)
    {
        private readonly HashSet<string> _known = [];
        private readonly Dictionary<string, Dictionary<string, string>> _names = [];
        private readonly List<string> _backups = owner.BackupFolders();
        private readonly List<RestoredFile> _restored = [];
        private readonly List<NotRestored> _left = [];
        private readonly List<string> _created = [];
        private int _alreadyThere;

        /// <summary>What the tasks remember about the folder.</summary>
        public RestoreMarks Tasks { get; } = new(owner._store, owner._places, to);

        /// <summary>Whether the files go back to their old paths, so that present ones make way.</summary>
        private bool IsInPlace => target.PlaceId is not null;

        public RestoreResult PutBack(IReadOnlyList<CheckpointFile> files, Action<RestoreProgress>? progress)
        {
            var needed = files.Where(f => !IsProbablyThere(f)).Sum(f => Math.Max(0, f.Size));
            if (owner._room.RoomOn(to)?.MissingFor(needed) is > 0 and var missing)
            {
                return new RestoreResult(RestoreOutcome.NoRoom, target) { MissingBytes = missing };
            }

            var twins = !IsInPlace ? [] : files.GroupBy(f => PathNames.Key(f.Path)).Where(g => g.Count() > 1)
                .Select(g => g.Key).ToHashSet();
            var done = 0;
            return ForEach(files, f => f.Path, file =>
            {
                progress?.Invoke(new RestoreProgress(done++, files.Count, file.Path));
                Check(file.Path);
                if (twins.Contains(PathNames.Key(file.Path)))
                {
                    throw new LeftException(RestoreReason.SameName);
                }

                Copy(file);
            });
        }

        /// <summary>Takes back what was done, the last file first (V1).</summary>
        public RestoreResult Undo(RestoreResult done)
        {
            var result = ForEach([.. done.Restored.Reverse()], f => f.Target, UndoOne);
            foreach (var folder in done.Created.Reverse())
            {
                TryRemoveFolder(folder);
            }

            return result;
        }

        /// <summary>Moves a file set aside back to its path in the same place.</summary>
        public RestoreResult BringBack(SetAsideFile file) => ForEach([file], f => f.Path, _ =>
        {
            Check(file.Path);
            var folder = SetAsideStore.FolderOf(to, file.Folder);
            if (SetAsideStore.Locate(to, file.Folder, file.Path) is not { } kept)
            {
                throw new LeftException(RestoreReason.NotInCopy);
            }

            CheckWay(file.Path);
            CheckPresent(file.Path);
            var hash = owner._mover.Hash(folder, file.Path, cancellationToken);
            if (File.Exists(Paths.Full(to, file.Path)) && HasContents(file.Path, file.Size, hash))
            {
                _alreadyThere++;
                return;
            }

            var made = CreateFolders(file.Path);
            var before = Tasks.Mark(file.Path, file.Size, File.GetLastWriteTimeUtc(kept), hash);
            try
            {
                var aside = owner._mover.SetAside.BringBack(to, file, rule);
                Tasks.Count(file.Path, isReplaced: aside is not null);
                Done(new RestoredFile(file.Path, file.Path, hash, aside));
            }
            catch
            {
                before();
                made.ForEach(RemoveCreated);
                throw;
            }
        });

        /// <summary>A file is as it was asked for, which the history gets to know at once.</summary>
        private void Done(RestoredFile file, FileAct? act = null)
        {
            _restored.Add(file);
            notes.Add(new HistoryItem(file.Target, act ?? (file.Aside is null ? FileAct.Copied : FileAct.Replaced)));
        }

        private RestoreResult ForEach<T>(IReadOnlyList<T> files, Func<T, string> pathOf, Action<T> act)
        {
            var outcome = RestoreOutcome.Done;
            foreach (var file in files)
            {
                try
                {
                    if (cancellationToken.IsCancellationRequested || noNewFile.IsCancellationRequested)
                    {
                        outcome = RestoreOutcome.Stopped;
                        break;
                    }

                    act(file);
                }
                catch (OperationCanceledException)
                {
                    outcome = RestoreOutcome.Stopped;
                    break;
                }
                catch (Exception e) when (e is LeftException or IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
                {
                    // A drive that is gone is one reason, not one for each file.
                    if (from is not null && !Directory.Exists(from))
                    {
                        outcome = RestoreOutcome.SourceAway;
                        break;
                    }

                    if (!Directory.Exists(to))
                    {
                        outcome = RestoreOutcome.TargetAway;
                        break;
                    }

                    _left.Add(new NotRestored(pathOf(file), ReasonOf(e)));
                }
            }

            return new RestoreResult(outcome, target)
            {
                Restored = _restored, Left = _left, Created = _created, AlreadyThere = _alreadyThere, MayAsk = Tasks.MayAsk(),
            };
        }

        private static RestoreReason ReasonOf(Exception e) => e switch
        {
            LeftException left => left.Reason,
            FileInUseException => RestoreReason.InUse,
            DamagedFileException => RestoreReason.Damaged,
            FileNotFoundException or DirectoryNotFoundException => RestoreReason.NotInCopy,
            PathTooLongException => RestoreReason.TooLong,
            IOException io when IsFull(io) => RestoreReason.NoRoom,
            _ => RestoreReason.Failed,
        };

        /// <summary>ERROR_HANDLE_DISK_FULL and ERROR_DISK_FULL; elsewhere, where only tests run, ENOSPC.</summary>
        private static bool IsFull(IOException e) =>
            OperatingSystem.IsWindows() ? (e.HResult & 0xFFFF) is 39 or 112 : e.HResult == 28;

        /// <summary>Whether a file of this size and time is there, which then needs no room. Its contents are compared later.</summary>
        private bool IsProbablyThere(CheckpointFile file)
        {
            try
            {
                return IsInPlace && WhyNot(file.Path) is null && new FileInfo(Paths.Full(to, file.Path)) is { Exists: true } there
                    && there.Length == file.Size && !Differ(there.LastWriteTimeUtc, file.ModifiedUtc);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        private static bool Differ(DateTime one, DateTime other) => (one - other).Duration() > RestoreMarks.Tolerance;

        private static void Check(string path)
        {
            if (WhyNot(path) is { } reason)
            {
                throw new LeftException(reason);
            }
        }

        /// <summary>Whether a path may be used at all, whatever it says in the list.</summary>
        private static RestoreReason? WhyNot(string path) =>
            path.Split('/', '\\').Any(n => n.Length == 0 || n is "." or "..") || FolderScanner.IsLeftOut(path) ? RestoreReason.LeadsElsewhere
            : WindowsNames.Find(path) is not null ? RestoreReason.NameNotAllowed
            : path.Split('/').Any(n => n.Length > LongestName) ? RestoreReason.TooLong
            : null;

        private void Copy(CheckpointFile file)
        {
            if (CheckpointStore.Locate(from!, file.Path, _known) is not { } there || !File.Exists(there))
            {
                throw new FileNotFoundException(null, file.Path);
            }

            // Without a list there is no fingerprint to compare with, so the file itself is read twice.
            var size = new FileInfo(there).Length;
            var hash = file.Hash;
            if (hash.Length == 0 && !hasList)
            {
                hash = owner._mover.Hash(from!, file.Path, cancellationToken);
            }
            else if (hash.Length == 0 || size != file.Size)
            {
                throw new DamagedFileException();
            }

            CheckWay(file.Path);
            if (size > DriveFormats.LargestFile(owner._room.FormatOf(to)))
            {
                throw new LeftException(RestoreReason.TooLarge);
            }

            var path = IsInPlace ? Spelled(file.Path) : FreeName(file.Path);
            if (IsInPlace)
            {
                CheckPresent(path);
                if (HasContents(path, size, hash))
                {
                    _alreadyThere++;
                    return;
                }
            }

            if (owner._room.RoomOn(to)?.MissingFor(size) is > 0)
            {
                throw new LeftException(RestoreReason.NoRoom);
            }

            var made = CreateFolders(path);
            Action undoMark = () => { };
            try
            {
                CopiedFile copy;
                while (true)
                {
                    try
                    {
                        copy = owner._mover.CopyChecked(
                            from!, to, file.Path, path, IsInPlace ? rule : null, hash,
                            () => undoMark = Tasks.Mark(path, size, File.GetLastWriteTimeUtc(there), hash), cancellationToken);
                        break;
                    }
                    catch (IOException) when (!IsInPlace && Path.Exists(Paths.Full(to, path)))
                    {
                        path = FreeName(file.Path); // somebody took the name meanwhile
                    }
                }

                var aside = copy.Aside is { } kept ? SetAsideStore.RunFolderOf(to, kept) : null;
                Tasks.Count(path, isReplaced: aside is not null);
                Done(new RestoredFile(file.Path, path, copy.Hash, aside));
            }
            catch
            {
                undoMark();
                made.ForEach(RemoveCreated);
                throw;
            }
        }

        private void UndoOne(RestoredFile file)
        {
            Check(file.Target);
            CheckWay(file.Target);
            CheckPresent(file.Target);
            var full = Paths.Full(to, file.Target);
            var isThere = File.Exists(full);
            if (isThere && owner._mover.Hash(to, file.Target, cancellationToken) != file.Hash)
            {
                throw new LeftException(RestoreReason.ChangedSince);
            }

            if (file.Aside is { } run)
            {
                if (SetAsideStore.Locate(to, run, file.Target) is not { } kept)
                {
                    throw new FileNotFoundException(null, file.Target);
                }

                var (size, modified) = (new FileInfo(kept).Length, File.GetLastWriteTimeUtc(kept));
                var hash = owner._mover.Hash(SetAsideStore.FolderOf(to, run), file.Target, cancellationToken);
                var undoMark = Tasks.Mark(file.Target, size, modified, hash);
                try
                {
                    var old = new SetAsideFile(run, file.Target, rule.RunUtc, rule.TaskId, rule.TaskName, default, rule.KeepDays, size);
                    var aside = owner._mover.SetAside.BringBack(to, old, rule);
                    Tasks.Count(file.Target, isReplaced: true);
                    Done(new RestoredFile(file.Path, file.Target, hash, aside));
                }
                catch
                {
                    undoMark();
                    throw;
                }
            }
            else if (isThere)
            {
                // Elsewhere it is only the copy that was just made: its original is where it was.
                owner._mover.RemoveFile(to, file.Target, IsInPlace ? rule : rule with { KeepDays = 0 });
                Tasks.Touch(file.Target);
                Done(file, FileAct.Removed);
            }
        }

        /// <summary>No link leads out of the folder, and no file has the name of a folder that is needed.</summary>
        private void CheckWay(string path)
        {
            if (Paths.Full(to, path).Length > LongestPath)
            {
                throw new LeftException(RestoreReason.TooLong);
            }

            foreach (var above in Paths.Above(path).Where(p => p.Length > 0))
            {
                var folder = new FileInfo(Paths.Full(to, above));
                if (folder.LinkTarget is not null)
                {
                    throw new LeftException(RestoreReason.LeadsElsewhere);
                }

                if (folder.Exists)
                {
                    throw new LeftException(RestoreReason.InTheWay);
                }
            }

            var full = Path.GetFullPath(Paths.Full(to, path));
            if (_backups.Any(b => Partition.Below(b, full) is not null))
            {
                throw new LeftException(RestoreReason.InBackup);
            }
        }

        /// <summary>Whether what has the name now can make way.</summary>
        private void CheckPresent(string path)
        {
            var present = new FileInfo(Paths.Full(to, path));
            if (present.LinkTarget is not null)
            {
                throw new LeftException(RestoreReason.LeadsElsewhere);
            }

            if (Directory.Exists(present.FullName))
            {
                throw new LeftException(RestoreReason.InTheWay);
            }

            if (present.Exists && (present.Attributes & FolderScanner.OnlineOnly) != 0)
            {
                throw new LeftException(RestoreReason.OnlineOnly);
            }

            FileMover.CheckNotInUse(to, path);
        }

        private bool HasContents(string path, long size, string hash) =>
            new FileInfo(Paths.Full(to, path)) is { Exists: true } there && there.Length == size
            && string.Equals(owner._mover.Hash(to, path, cancellationToken), hash, StringComparison.OrdinalIgnoreCase);

        /// <summary>The path as the present file spells its name, so that undoing leaves that as it was too.</summary>
        private string Spelled(string path)
        {
            var folder = Path.GetDirectoryName(Paths.Full(to, path))!;
            if (!_names.TryGetValue(folder, out var names))
            {
                _names[folder] = names = new(PathNames.Comparer);
                if (Directory.Exists(folder))
                {
                    foreach (var name in Directory.EnumerateFiles(folder).Select(f => Path.GetFileName(f)))
                    {
                        names[name] = name;
                    }
                }
            }

            return names.TryGetValue(Paths.NameOf(path), out var there) && File.Exists(Path.Combine(folder, there))
                ? Paths.Beside(path, there)
                : path;
        }

        /// <summary>"Notes 2.txt" when "Notes.txt" is taken (C4).</summary>
        private string FreeName(string path)
        {
            var name = Paths.NameOf(path);
            var (stem, ending) = (Path.GetFileNameWithoutExtension(name), Path.GetExtension(name));
            if (stem.Length == 0)
            {
                (stem, ending) = (name, ""); // ".gitignore"
            }

            for (var n = 1; ; n++)
            {
                var free = n == 1 ? path : Paths.Beside(path, $"{stem} {n}{ending}");
                Check(free);
                var full = new FileInfo(Paths.Full(to, free));
                if (!Path.Exists(full.FullName) && full.LinkTarget is null)
                {
                    return free;
                }
            }
        }

        private List<string> CreateFolders(string path)
        {
            List<string> made = [];
            foreach (var above in Paths.Above(path).Where(p => p.Length > 0).OrderBy(p => p.Length))
            {
                if (!Directory.Exists(Paths.Full(to, above)))
                {
                    owner._mover.CreateFolder(to, above);
                    made.Insert(0, above);
                    _created.Add(above);
                }
            }

            return made;
        }

        private void RemoveCreated(string folder)
        {
            if (TryRemoveFolder(folder))
            {
                _created.Remove(folder);
            }
        }

        private bool TryRemoveFolder(string folder)
        {
            try
            {
                owner._mover.RemoveFolder(to, folder);
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return false; // something else is in it by now
            }
        }
    }
}
