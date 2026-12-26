using System.ComponentModel;
using System.Globalization;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>The state behind "What is this drive?" (DLG-PLACE-01).</summary>
public sealed class DriveDialogViewModel : INotifyPropertyChanged
{
    private readonly DriveQuestion? _question;
    private string _name;
    private bool _offSite;

    /// <summary>S1: a drive that is not known yet.</summary>
    public DriveDialogViewModel(Partition partition)
        : this(null, [partition], Texts.DriveTitleNew, null)
    {
        _name = partition.Name;
    }

    /// <summary>S2 and S3: only the user can tell what is connected.</summary>
    public DriveDialogViewModel(DriveQuestion question)
        : this(
            question, question.Partitions,
            Format(question.Kind == DriveQuestionKind.Twins ? Texts.DriveTitleTwins : Texts.DriveTitleUnsure, question.Drive.Name),
            ReasonFor(question))
    {
        if (question is { Kind: DriveQuestionKind.Unsure, PartitionMatches: false })
        {
            SerialNumber = Format(Texts.DriveSerialChanged, SerialNumber, question.Drive.Name, question.Drive.PartitionSerial);
        }

        _name = question.Drive.Name;
        _offSite = question.Drive.OffSite;
    }

    private DriveDialogViewModel(DriveQuestion? question, IReadOnlyList<Partition> partitions, string title, string? reason)
    {
        _question = question;
        _name = "";
        Title = title;
        Reason = reason;
        PartitionName = Join(partitions, p => p.Name);
        SerialNumber = Join(partitions, p => p.Serial);
        SizeAndFormat = Join(partitions, p => $"{SizeText.Of(p.Size)}, {p.Format}");
        Letter = Join(partitions, p => p.Root.TrimEnd('\\'));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title { get; }

    /// <summary>Why BackSync asks: what matches and what does not. Null for a new drive.</summary>
    public string? Reason { get; }

    /// <summary>Why the last answer had no effect, or null.</summary>
    public string? Problem { get; init; }

    public string PartitionName { get; }

    public string SerialNumber { get; }

    public string SizeAndFormat { get; }

    public string Letter { get; }

    public string Name
    {
        get => _name;
        set
        {
            _name = value;
            Changed();
        }
    }

    public bool OffSite
    {
        get => _offSite;
        set
        {
            _offSite = value;
            Changed();
        }
    }

    /// <summary>S2 only.</summary>
    public bool ShowsChoices => _question?.Kind == DriveQuestionKind.Unsure;

    /// <summary>The name and where the drive is kept: for a drive that BackSync is going to use.</summary>
    public bool ShowsDetails => _question is null || (ShowsChoices && Answer != DriveAnswer.SomethingElse);

    /// <summary>False when the known drive itself is connected too.</summary>
    public bool CanBeKnown => ShowsChoices && !_question!.IsElsewhere;

    public string KnownText => Format(Texts.DriveKnown, _question?.Drive.Name);

    public string ReplacementText => Format(Texts.DriveReplacement, _question?.Drive.Name);

    public DriveAnswer Answer { get; private set; } = DriveAnswer.SomethingElse;

    public bool IsKnown
    {
        get => Answer == DriveAnswer.Known;
        set => Choose(value, DriveAnswer.Known);
    }

    public bool IsReplacement
    {
        get => Answer == DriveAnswer.Replacement;
        set => Choose(value, DriveAnswer.Replacement);
    }

    public bool IsSomethingElse
    {
        get => Answer == DriveAnswer.SomethingElse;
        set => Choose(value, DriveAnswer.SomethingElse);
    }

    public bool CanConfirm => !ShowsDetails || !string.IsNullOrWhiteSpace(Name);

    public string ConfirmText => _question?.Kind == DriveQuestionKind.Twins ? Texts.DriveCheckAgain : Texts.DriveContinue;

    private static string ReasonFor(DriveQuestion question)
    {
        var text = question switch
        {
            { Kind: DriveQuestionKind.Twins } => Texts.DriveReasonTwins,
            { MarkerMatches: true } => Texts.DriveReasonMark,
            { MarkerId: not null } => Texts.DriveReasonOtherMark,
            { PartitionMatches: true, HardwareMatches: true } => Texts.DriveReasonBothNumbers,
            { PartitionMatches: true } => Texts.DriveReasonNumber,
            _ => Texts.DriveReasonDevice,
        };
        var reason = Format(text, question.Drive.Name);
        return question.IsElsewhere ? $"{reason} {Format(Texts.DriveReasonElsewhere, question.Drive.Name)}" : reason;
    }

    private static string Join(IReadOnlyList<Partition> partitions, Func<Partition, string> text) =>
        string.Join(", ", partitions.Select(text));

    private static string Format(string text, params object?[] values) =>
        string.Format(CultureInfo.CurrentCulture, text, values);

    // A radio button that is switched off says so too; the one that is switched on counts.
    private void Choose(bool isChosen, DriveAnswer answer)
    {
        if (isChosen)
        {
            Answer = answer;
            Changed();
        }
    }

    private void Changed() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
}
