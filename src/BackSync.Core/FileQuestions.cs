namespace BackSync.Core;

/// <summary>The open questions about the files of a link, while a run plans and carries out its steps (R-SAF-001).</summary>
/// <param name="nameOfB">The name of the place on side B, for <see cref="FileAnswer.Both"/>.</param>
/// <param name="notes">Gets each question once, when it is new.</param>
/// <remarks>
/// They are written as soon as something is known, and only where something is new, so that an answer given during the
/// run is not lost.
/// </remarks>
internal sealed class FileQuestions(IStore store, Guid linkId, string nameOfB, DateTime nowUtc, HistoryRun notes)
{
    private readonly Dictionary<string, OpenQuestion> _open =
        store.GetQuestions().Where(q => q.LinkId == linkId).ToDictionary(q => q.Asked.Path, PathNames.Comparer);

    public string NameOfB => nameOfB;

    public OpenQuestion? On(string path) => _open.GetValueOrDefault(path);

    /// <summary>
    /// Raises the questions of the plan, and withdraws those that have become pointless (C7). One about a path that the
    /// plan leaves alone stays: nothing is known about it now.
    /// </summary>
    public void Look(SyncPlan plan)
    {
        if (_open.Count > 0)
        {
            var left = plan.Skipped.Select(s => s.Path).ToHashSet(PathNames.Comparer);
            var kept = plan.Questions.Select(q => q.Path).Concat(plan.Steps.Select(s => s.Path)).ToHashSet(PathNames.Comparer);
            foreach (var path in _open.Keys.Where(p => !kept.Contains(p) && !Paths.Above(p).Prepend(p).Any(left.Contains)).ToList())
            {
                Close(path);
            }
        }

        foreach (var question in plan.Questions)
        {
            Ask(question);
        }
    }

    /// <summary>Asks, unless the user is asked this already. An answer about something else is dropped (C5).</summary>
    public void Ask(SyncQuestion question)
    {
        if (On(question.Path) is { } open && open.Asked.IsSame(question) && (open.Answer is not { } answer || question.CanBeAnswered(answer)))
        {
            return;
        }

        var asked = _open[question.Path] = new OpenQuestion(Guid.NewGuid(), linkId, question, nowUtc);
        notes.Write(note => store.SaveQuestion(asked, note), new HistoryItem(question.Path, FileAct.Asked));
    }

    public void Close(string path)
    {
        if (_open.Remove(path, out var open))
        {
            store.RemoveQuestion(open.Id);
        }
    }
}
