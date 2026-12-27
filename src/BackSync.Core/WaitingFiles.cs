namespace BackSync.Core;

/// <summary>A question about a file with what the user needs to answer it (DLG-SAFE-01).</summary>
/// <param name="PlaceA">The name of the place on the first side.</param>
/// <param name="AwayA">Whether that place cannot be reached now. An answer is then carried out later (R-SAF-001.C6).</param>
public sealed record WaitingFile(OpenQuestion Question, string PlaceA, string PlaceB, bool AwayA, bool AwayB)
{
    /// <summary>For how long the task keeps what it replaces and removes; 0 when it does not.</summary>
    public int KeepDays { get; init; } = TaskSetup.KeepDays;
}

/// <summary>Shows the questions about files, and takes the answers to the versions that were shown (R-SAF-001).</summary>
/// <remarks>It looks at places that can be slow to answer: not for the thread of the user interface.</remarks>
public sealed class WaitingFiles(IStore store, PlaceRegistry places, IScanner scanner, TimeProvider time, HistoryLog? history = null)
{
    /// <summary>The questions without an answer, the oldest first, each about the versions that are there now.</summary>
    public IReadOnlyList<WaitingFile> Look() => Look(null);

    private List<WaitingFile> Look(Guid? only)
    {
        var links = store.GetTasks().SelectMany(t => t.Links.Select(l => (l.Id, A: t.SourceId, B: l.DestinationId, t.KeepDays))).ToDictionary(l => l.Id);
        var names = store.GetPlaces().ToDictionary(p => p.Id, p => p.Name);
        Dictionary<Guid, string?> paths = [];
        List<WaitingFile> waiting = [];
        foreach (var question in store.GetQuestions().Where(q => q.Answer is null && (only is null || q.Id == only) && links.ContainsKey(q.LinkId)))
        {
            var (_, a, b, keepDays) = links[question.LinkId];
            var (rootA, rootB) = (PathOf(a), PathOf(b));
            waiting.Add(new WaitingFile(
                Refresh(question, rootA, rootB), names.GetValueOrDefault(a, ""), names.GetValueOrDefault(b, ""), rootA is null, rootB is null) { KeepDays = keepDays });
        }

        return waiting;

        string? PathOf(Guid place) => paths.TryGetValue(place, out var path) ? path : paths[place] = places.Resolve(place);
    }

    /// <summary>
    /// Remembers the answer for the next run. False when a version has changed since it was shown, or the question is
    /// not open any more: then nothing was decided (C5).
    /// </summary>
    public bool Answer(Guid questionId, FileAnswer answer)
    {
        if (Look(questionId) is not [var shown]
            || shown.Question.Id != questionId
            || !shown.Question.Asked.CanBeAnswered(answer)
            || !store.AnswerQuestion(questionId, answer))
        {
            return false;
        }

        var task = store.GetTasks().FirstOrDefault(t => t.Links.Any(l => l.Id == shown.Question.LinkId));
        history?.Add(new HistoryEntry(0, HistoryKind.FileAnswer, default)
        {
            TaskId = task?.Id, LinkId = shown.Question.LinkId, Task = task?.Name ?? "", Purpose = task?.Purpose,
            From = shown.PlaceA, To = shown.PlaceB, Path = shown.Question.Asked.Path, Answer = answer.ToString(),
        });
        return true;
    }

    /// <summary>Copies the version into the folder, so that opening it cannot change it (DLG-SAFE-01.I2).</summary>
    /// <returns>The path of the copy, or null when the version cannot be reached or is a folder.</returns>
    public string? CopyTo(string folder, Guid questionId, Side side)
    {
        if (store.GetQuestions().FirstOrDefault(q => q.Id == questionId) is not { } question
            || (side == Side.A ? question.Asked.A : question.Asked.B) is not { IsFolder: false } version
            || store.GetTasks().FirstOrDefault(t => t.Links.Any(l => l.Id == question.LinkId)) is not { } task
            || places.Resolve(side == Side.A ? task.SourceId : task.Links.First(l => l.Id == question.LinkId).DestinationId) is not { } root)
        {
            return null;
        }

        return CopyTo(folder, root, version.Path);
    }

    /// <summary>The same for a file of a folder, before there is a question about it.</summary>
    /// <param name="cancellationToken">Gives up a large file, so that its drive can be let go. Nothing of the copy stays.</param>
    public static string CopyTo(string folder, string root, string path, CancellationToken cancellationToken = default)
    {
        var target = Path.Combine(folder, Guid.NewGuid().ToString("N"), Paths.NameOf(path));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        Copy(Paths.Full(root, path), target, cancellationToken);
        File.SetAttributes(target, FileAttributes.ReadOnly); // so that nobody works on in the copy
        return target;
    }

    private static void Copy(string from, string target, CancellationToken cancellationToken)
    {
        if (!cancellationToken.CanBeCanceled)
        {
            File.Copy(from, target);
            return;
        }

        try
        {
            using (var source = File.OpenRead(from))
            using (var copy = File.Create(target))
            {
                source.CopyToAsync(copy, cancellationToken).GetAwaiter().GetResult();
            }

            File.SetLastWriteTimeUtc(target, File.GetLastWriteTimeUtc(from));
        }
        catch
        {
            File.Delete(target);
            Directory.Delete(Path.GetDirectoryName(target)!);
            throw;
        }
    }

    /// <summary>Deletes the copies made there earlier. One that is still open stays until the next time.</summary>
    public static void DeleteCopies(string folder)
    {
        foreach (var copy in Directory.Exists(folder) ? Directory.GetDirectories(folder) : [])
        {
            try
            {
                foreach (var file in Directory.GetFiles(copy))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                    File.Delete(file);
                }

                Directory.Delete(copy);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // open in a program
            }
        }
    }

    /// <summary>
    /// Asks again when a file is another one now. What a run has to find out is left to it: a file that seems to be gone,
    /// and what is in a folder.
    /// </summary>
    private OpenQuestion Refresh(OpenQuestion question, string? rootA, string? rootB)
    {
        var asked = question.Asked;
        if (rootA is null || rootB is null || asked.HasFolder)
        {
            return question;
        }

        try
        {
            var a = scanner.Find(rootA, asked.A?.Path ?? asked.Path);
            var b = scanner.Find(rootB, asked.B?.Path ?? asked.Path);
            var now = new SyncQuestion(a is null || b is null ? QuestionKind.EditedAndDeleted : QuestionKind.TwoVersions, asked.Path, a, b);
            if (now.HasFolder || (a is null && asked.A is not null) || (b is null && asked.B is not null) || now.IsSame(asked))
            {
                return question;
            }

            var again = new OpenQuestion(Guid.NewGuid(), question.LinkId, now, time.GetUtcNow().UtcDateTime);
            store.SaveQuestion(again);
            return again;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return question; // not known now
        }
    }
}
